using System.Text.Json;
using F123Launcher.Core;

namespace F123Launcher.Infrastructure;

/// <summary>One pending transaction per store. Never write into the game without a durable journal.</summary>
public sealed class ModInstaller
{
    private readonly LauncherStore store;
    private readonly IGameRuntime runtime;
    private readonly Func<string, long> availableSpace;
    private readonly Action<InstallCheckpoint> checkpoint;
    public string JournalPath => Path.Combine(store.Root, "installation.json");
    public string BackupsDirectory => Path.Combine(store.Root, "backups");

    public ModInstaller(LauncherStore store, IGameRuntime runtime)
        : this(store, runtime, path => new DriveInfo(Path.GetPathRoot(Path.GetFullPath(path))!).AvailableFreeSpace, _ => { }) { }

    internal ModInstaller(LauncherStore store, IGameRuntime runtime,
        Func<string, long> availableSpace, Action<InstallCheckpoint> checkpoint)
    {
        this.store = store;
        this.runtime = runtime;
        this.availableSpace = availableSpace;
        this.checkpoint = checkpoint;
    }

    public InstallationJournal? GetPending()
    {
        SafeFiles.RejectLinks(JournalPath);
        if (!File.Exists(JournalPath)) return null;
        var journal = JsonSerializer.Deserialize<InstallationJournal>(File.ReadAllText(JournalPath), LauncherStore.Json)
            ?? throw new InvalidDataException("Diário de instalação vazio. Preserve installation.json e backups/.");
        ValidateJournal(journal);
        return journal.State == InstallationState.Restored ? null : journal;
    }

    public InstallationPreview Preview(string gameDirectory, InstallPlan plan)
    {
        using var operation = Lock();
        EnsureIdle();
        var game = ValidateGame(gameDirectory);
        var files = Inspect(game, plan);
        CheckSpace(game, files);
        return new(files.Count, files.Count(f => f.File.OriginalHash is not null), files.Sum(f => f.File.ModLength));
    }

    public string ValidateUnmodifiedLaunch(string gameDirectory)
    {
        using var operation = Lock();
        EnsureIdle();
        return ValidateGame(gameDirectory);
    }

    public InstallationJournal Apply(string gameDirectory, InstallPlan plan)
    {
        using var operation = Lock();
        EnsureIdle();
        var game = ValidateGame(gameDirectory);
        var files = Inspect(game, plan);
        CheckSpace(game, files);
        var journal = new InstallationJournal(1, Guid.NewGuid().ToString("N"), game,
            SafeFiles.Hash(SafeFiles.Resolve(game, "F1_23.exe")), DateTimeOffset.UtcNow,
            InstallationState.Prepared, files.Select(f => f.File).ToList());
        var backupRoot = BackupRoot(journal);
        Directory.CreateDirectory(backupRoot);
        // Prepare every payload and verified backup before the first game write.
        // Failure here leaves only an unused backup directory, never a modified game.
        for (var i = 0; i < files.Count; i++)
        {
            EnsureStopped();
            var (file, source) = files[i];
            var target = SafeFiles.Resolve(game, file.Target);
            SafeFiles.CopyDurable(source, DataPath(journal, i, "mod"));
            if (!SafeFiles.Matches(DataPath(journal, i, "mod"), file.ModHash))
                throw new InvalidDataException($"Conteúdo do mod foi alterado: {file.Target}");
            if (file.OriginalHash is not null)
            {
                SafeFiles.CopyDurable(target, DataPath(journal, i, "original"));
                if (!SafeFiles.Matches(DataPath(journal, i, "original"), file.OriginalHash))
                    throw new InvalidDataException($"Original mudou durante o backup: {file.Target}");
            }
        }
        Save(journal);
        try
        {
            checkpoint(InstallCheckpoint.JournalSaved);
            journal = journal with { State = InstallationState.Applying };
            Save(journal);
            for (var i = 0; i < files.Count; i++)
            {
                EnsureStopped();
                EnsureBuild(journal);
                var file = journal.Files[i];
                var target = SafeFiles.Resolve(game, file.Target);
                if (!SafeFiles.Matches(target, file.OriginalHash))
                    throw new InvalidDataException($"Arquivo mudou após o backup: {file.Target}");
                journal.Files[i] = file with { WriteStarted = true };
                Save(journal); // Write-ahead: recovery also handles a crash before the rename.
                Replace(journal, i, DataPath(journal, i, "mod"), file.ModHash, file.OriginalHash);
                checkpoint(InstallCheckpoint.FileReplaced);
            }
            journal = journal with { State = InstallationState.Applied };
            Save(journal);
            return journal;
        }
        catch (Exception failure)
        {
            try { RestoreCore(journal); }
            catch (Exception recovery)
            {
                throw new AggregateException("A instalação falhou e há restauração pendente. Preserve os backups e use Restaurar originais.", failure, recovery);
            }
            throw;
        }
    }

    public void Restore()
    {
        using var operation = Lock();
        var pending = GetPending();
        if (pending is not null) RestoreCore(pending);
    }

    public void MarkLaunchRequested() => ChangeSessionState(InstallationState.LaunchRequested);
    public void MarkRunning() => ChangeSessionState(InstallationState.Running);

    private void ChangeSessionState(InstallationState state)
    {
        using var operation = Lock();
        var journal = GetPending() ?? throw new InvalidOperationException("Não há mods aplicados.");
        if (journal.State is not (InstallationState.Applied or InstallationState.LaunchRequested or InstallationState.Running))
            throw new InvalidOperationException("A instalação ainda não foi concluída.");
        Save(journal with { State = state });
    }

    private void RestoreCore(InstallationJournal journal)
    {
        EnsureStopped();
        EnsureBuild(journal);
        // Validate the whole recovery first. Do not silently overwrite external edits or bad backups.
        for (var i = 0; i < journal.Files.Count; i++)
        {
            var file = journal.Files[i];
            if (!file.WriteStarted || file.Restored) continue;
            var target = SafeFiles.Resolve(journal.GameDirectory, file.Target);
            if (!SafeFiles.Matches(target, file.OriginalHash) && !SafeFiles.Matches(target, file.ModHash))
                throw new InvalidDataException($"Alteração externa em {file.Target}. Restauração interrompida; backup preservado em {BackupRoot(journal)}.");
            if (file.OriginalHash is not null && !SafeFiles.Matches(DataPath(journal, i, "original"), file.OriginalHash))
                throw new InvalidDataException($"Backup ausente ou corrompido: {file.Target}. Nenhum backup será substituído.");
            CheckTemporary(journal, i, file);
        }
        journal = journal with { State = InstallationState.Restoring };
        Save(journal);
        checkpoint(InstallCheckpoint.BeforeRestore);
        for (var i = journal.Files.Count - 1; i >= 0; i--)
        {
            var file = journal.Files[i];
            if (!file.WriteStarted || file.Restored) continue;
            EnsureStopped();
            EnsureBuild(journal);
            var target = SafeFiles.Resolve(journal.GameDirectory, file.Target);
            if (!SafeFiles.Matches(target, file.OriginalHash))
            {
                if (!SafeFiles.Matches(target, file.ModHash))
                    throw new InvalidDataException($"Arquivo mudou durante a restauração: {file.Target}");
                if (file.OriginalHash is null) File.Delete(target);
                else Replace(journal, i, DataPath(journal, i, "original"), file.OriginalHash, file.ModHash);
            }
            var temporary = TemporaryPath(journal, i);
            CheckTemporary(journal, i, file);
            if (File.Exists(temporary)) File.Delete(temporary);
            if (!SafeFiles.Matches(target, file.OriginalHash)) throw new IOException($"Restauração não confirmada: {file.Target}");
            checkpoint(InstallCheckpoint.FileRestored);
            journal.Files[i] = file with { Restored = true };
            Save(journal);
        }
        journal = journal with { State = InstallationState.Restored };
        Save(journal);
        // Keep recovery evidence and all originals. Never rotate backups over an unresolved operation.
    }

    private void Replace(InstallationJournal journal, int index, string source, string hash, string? expected)
    {
        var file = journal.Files[index];
        var target = SafeFiles.Resolve(journal.GameDirectory, file.Target);
        var temporary = TemporaryPath(journal, index);
        CheckTemporary(journal, index, file);
        if (File.Exists(temporary)) File.Delete(temporary);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        SafeFiles.RejectLinks(target);
        SafeFiles.CopyDurable(source, temporary);
        if (!SafeFiles.Matches(temporary, hash)) throw new InvalidDataException("Cópia temporária não passou na verificação de integridade.");
        EnsureStopped();
        if (!SafeFiles.Matches(target, expected)) throw new InvalidDataException($"Destino mudou antes da substituição: {file.Target}");
        // Same-directory rename: a crash cannot leave a partially copied target file.
        File.Move(temporary, target, true);
        if (!SafeFiles.Matches(target, hash)) throw new IOException($"Gravação não confirmada: {file.Target}");
    }

    private List<(InstallationFile File, string Source)> Inspect(string game, InstallPlan plan)
    {
        // Rebuild instead of trusting a caller's conflict list.
        var verified = InstallPlanner.Create(plan.Mods, new("install", plan.Mods.Select(m => m.Manifest.Id).ToList()));
        if (!verified.CanApply) throw new InvalidDataException("Selecione mods sem conflitos antes de aplicar.");
        var result = new List<(InstallationFile File, string Source)>();
        foreach (var mod in verified.Mods)
        {
            var directory = SafeFiles.Root(mod.Directory);
            var expected = SafeFiles.Root(Path.Combine(store.LibraryDirectory, mod.Manifest.Id));
            if (!directory.Equals(expected, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Mod fora da biblioteca do launcher.");
            foreach (var file in mod.Manifest.Files)
            {
                var source = SafeFiles.Resolve(directory, file.Source);
                if (!SafeFiles.Matches(source, file.Sha256)) throw new InvalidDataException($"Mod alterado ou ausente: {file.Source}");
                var target = SafeFiles.Resolve(game, file.Target);
                var originalHash = File.Exists(target) ? SafeFiles.Hash(target) : null;
                result.Add((new(file.Target, originalHash, file.Sha256, new FileInfo(source).Length), source));
            }
        }
        var targets = result.Select(f => f.File.Target).ToList();
        if (targets.Any(a => targets.Any(b => b.StartsWith(a + "/", StringComparison.OrdinalIgnoreCase))))
            throw new InvalidDataException("Conflito entre destino de arquivo e pasta.");
        return result;
    }

    private string ValidateGame(string path)
    {
        var game = SafeFiles.Root(path);
        SafeFiles.RejectLinks(game);
        if (!Directory.Exists(game) || !File.Exists(SafeFiles.Resolve(game, "F1_23.exe")))
            throw new InvalidDataException("Selecione uma pasta existente que contenha F1_23.exe.");
        var data = SafeFiles.Root(store.Root);
        if (game.Equals(data, StringComparison.OrdinalIgnoreCase)
            || data.StartsWith(game + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || game.StartsWith(data + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("A pasta do jogo e os dados do launcher devem estar separados.");
        return game;
    }

    private void EnsureBuild(InstallationJournal journal)
    {
        var game = ValidateGame(journal.GameDirectory);
        if (!SafeFiles.Matches(SafeFiles.Resolve(game, "F1_23.exe"), journal.ExecutableHash))
            throw new InvalidDataException("O executável do jogo mudou após o backup. Operação bloqueada para não misturar versões; preserve installation.json e backups/.");
    }

    private void EnsureIdle()
    {
        EnsureStopped();
        if (GetPending() is not null) throw new InvalidOperationException("Restaure a instalação pendente antes de aplicar outro perfil.");
    }

    private void EnsureStopped()
    {
        if (runtime.IsRunning) throw new InvalidOperationException("Feche o F1 23 antes de modificar ou restaurar arquivos.");
    }

    private FileStream Lock()
    {
        SafeFiles.RejectLinks(store.Root);
        var path = Path.Combine(store.Root, "installation.lock");
        SafeFiles.RejectLinks(path);
        return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    private void CheckSpace(string game, List<(InstallationFile File, string Source)> files)
    {
        const long reserve = 16 * 1024 * 1024;
        long storage = reserve;
        long temporary = 0;
        foreach (var (file, _) in files)
        {
            var originalLength = file.OriginalHash is null ? 0 : new FileInfo(SafeFiles.Resolve(game, file.Target)).Length;
            storage = checked(storage + originalLength + file.ModLength);
            temporary = Math.Max(temporary, Math.Max(originalLength, file.ModLength));
        }
        var sameVolume = string.Equals(Path.GetPathRoot(game), Path.GetPathRoot(SafeFiles.Root(store.Root)), StringComparison.OrdinalIgnoreCase);
        if (availableSpace(store.Root) < checked(storage + (sameVolume ? temporary + reserve : 0))
            || (!sameVolume && availableSpace(game) < checked(temporary + reserve)))
            throw new IOException("Espaço em disco insuficiente para backups, conteúdo e substituição temporária.");
    }

    private string BackupRoot(InstallationJournal journal)
    {
        var root = Path.Combine(BackupsDirectory, journal.Id);
        SafeFiles.RejectLinks(root);
        return root;
    }
    private string DataPath(InstallationJournal journal, int index, string suffix) =>
        SafeFiles.Resolve(BackupRoot(journal), $"{index:D6}.{suffix}");
    private static string TemporaryPath(InstallationJournal journal, int index)
    {
        var target = SafeFiles.Resolve(journal.GameDirectory, journal.Files[index].Target);
        var path = Path.Combine(Path.GetDirectoryName(target)!, $".f123-{journal.Id}-{index:D6}.tmp");
        SafeFiles.RejectLinks(path);
        return path;
    }
    private static void CheckTemporary(InstallationJournal journal, int index, InstallationFile file)
    {
        var temporary = TemporaryPath(journal, index);
        if (Directory.Exists(temporary)) throw new InvalidDataException("Pasta inesperada no caminho temporário.");
        // A crash during CopyDurable may leave a partial file, so ownership comes from the unique
        // journal ID, reserved filename and WriteStarted record, not the incomplete content hash.
        if (File.Exists(temporary) && !file.WriteStarted)
            throw new InvalidDataException("Arquivo temporário inesperado antes do início da escrita.");
    }

    private void Save(InstallationJournal journal)
    {
        SafeFiles.WriteJson(Path.Combine(BackupRoot(journal), "journal.json"), journal);
        SafeFiles.WriteJson(JournalPath, journal);
    }

    private static void ValidateJournal(InstallationJournal journal)
    {
        if (journal.SchemaVersion != 1 || !Guid.TryParseExact(journal.Id, "N", out _)
            || !Enum.IsDefined(journal.State) || journal.Files is not { Count: > 0 }
            || string.IsNullOrWhiteSpace(journal.GameDirectory) || journal.ExecutableHash is not { Length: 64 })
            throw new InvalidDataException("Diário inválido. Preserve o arquivo e os backups para recuperação.");
        // Reuse all target/hash restrictions; do not trust editable journal paths.
        ManifestValidator.Validate(new(1, "recovery", "Recovery", "Launcher", "1", "f1-23", "",
            journal.Files.Select((f, i) => new ModFile($"content/{i}", f.Target, f.ModHash)).ToList()));
        foreach (var file in journal.Files)
            if (file.OriginalHash is not null && (file.OriginalHash.Length != 64 || !file.OriginalHash.All(Uri.IsHexDigit)))
                throw new InvalidDataException("Hash original inválido no diário.");
    }
}

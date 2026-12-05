using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using System.Diagnostics;
using F123Launcher.Core;
using F123Launcher.Infrastructure;

internal static class InstallationTests
{
    public static async Task RunAsync(string testRoot)
    {
        using (var f = new Fixture(testRoot))
        {
            await new GameSession(f.Installer, f.Runtime).ApplyAndPlayAsync(f.Game, new([], []), GameLaunchMode.Executable, _ => { });
            Check(f.Runtime.Launched && File.ReadAllText(f.Existing) == "original" && !File.Exists(f.Added),
                "Perfil vazio inicia o jogo sem modificar arquivos");
            Check(!File.Exists(f.Installer.JournalPath) && !Directory.Exists(f.Installer.BackupsDirectory),
                "Sessão sem mods não cria diário nem backups");
        }
        using (var f = new Fixture(testRoot))
        {
            f.Installer.Apply(f.Game, f.Plan);
            await RejectAsync(() => new GameSession(f.Installer, f.Runtime).PlayWithoutModsAsync(f.Game, GameLaunchMode.Steam, _ => { }),
                "Sessão sem mods bloqueada se houver mods pendentes de restauração");
            Check(!f.Runtime.Launched, "Pendência não permite iniciar o jogo como se estivesse sem mods");
            f.Installer.Restore();
        }
        using (var f = new Fixture(testRoot))
        {
            var preview = f.Installer.Preview(f.Game, f.Plan);
            Check(preview is { FileCount: 2, ExistingFiles: 1 }, "Prévia não modifica o jogo");
            Check(File.ReadAllText(f.Existing) == "original" && !File.Exists(f.Added), "Originais intactos após prévia");
            var journal = f.Installer.Apply(f.Game, f.Plan);
            Check(journal.State == InstallationState.Applied && File.ReadAllText(f.Existing) == "replacement"
                  && File.ReadAllText(f.Added) == "new-file", "Substituição e arquivo novo aplicados");
            Check(File.ReadAllText(Path.Combine(f.Store.Root, "backups", journal.Id, "000000.original")) == "original", "Backup exato persistido");
            Reject(() => f.Installer.Apply(f.Game, f.Plan), "Outra aplicação bloqueada enquanto houver sessão pendente");
            // New service instance simulates reopening the launcher after termination.
            var reopened = new ModInstaller(f.Store, f.Runtime);
            reopened.Restore();
            Check(File.ReadAllText(f.Existing) == "original" && !File.Exists(f.Added) && reopened.GetPending() is null,
                "Recuperação em nova instância restaura e remove apenas arquivos novos");
            reopened.Restore();
            Check(reopened.GetPending() is null, "Restauração repetida é idempotente");
            Check(File.Exists(Path.Combine(f.Store.Root, "backups", journal.Id, "000000.original")), "Backups mantidos após restauração");
        }
        using (var f = new Fixture(testRoot))
        {
            RunCrashWorker("--crash-apply", f.Root, 73);
            Check(File.ReadAllText(f.Existing) == "replacement" && f.Installer.GetPending() is not null,
                "Término abrupto do processo deixa diário em disco");
            new ModInstaller(f.Store, f.Runtime).Restore();
            Check(File.ReadAllText(f.Existing) == "original" && !File.Exists(f.Added), "Recuperação após término real do processo de aplicação");
            f.Installer.Apply(f.Game, f.Plan);
            RunCrashWorker("--crash-restore", f.Root, 74);
            new ModInstaller(f.Store, f.Runtime).Restore();
            Check(File.ReadAllText(f.Existing) == "original" && !File.Exists(f.Added), "Recuperação após término real do processo de restauração");
        }
        using (var f = new Fixture(testRoot))
        {
            var installer = f.WithHook(step => { if (step == InstallCheckpoint.FileReplaced) throw new IOException("Simulated disk failure"); });
            Reject(() => installer.Apply(f.Game, f.Plan), "Falha depois da primeira substituição é reportada");
            Check(File.ReadAllText(f.Existing) == "original" && !File.Exists(f.Added) && installer.GetPending() is null,
                "Rollback automático após aplicação parcial");
        }
        using (var f = new Fixture(testRoot))
        {
            var installer = f.WithHook(step =>
            {
                if (step is InstallCheckpoint.FileReplaced or InstallCheckpoint.BeforeRestore)
                    throw new IOException("Simulated interruption");
            });
            Reject(() => installer.Apply(f.Game, f.Plan), "Interrupção mantém diário recuperável");
            Check(installer.GetPending() is not null && File.ReadAllText(f.Existing) == "replacement", "Diário sobrevive à falha do rollback");
            new ModInstaller(f.Store, f.Runtime).Restore();
            Check(File.ReadAllText(f.Existing) == "original" && !File.Exists(f.Added), "Recuperação de aplicação interrompida");
        }
        using (var f = new Fixture(testRoot))
        {
            f.Installer.Apply(f.Game, f.Plan);
            var installer = f.WithHook(step => { if (step == InstallCheckpoint.FileRestored) throw new IOException("Simulated crash after restore rename"); });
            Reject(installer.Restore, "Interrupção durante restauração é reportada");
            new ModInstaller(f.Store, f.Runtime).Restore();
            Check(File.ReadAllText(f.Existing) == "original" && !File.Exists(f.Added), "Retomada de restauração parcial");
        }
        using (var f = new Fixture(testRoot))
        {
            var journal = f.Installer.Apply(f.Game, f.Plan);
            File.WriteAllText(f.Existing, "external-edit");
            Reject(f.Installer.Restore, "Alteração externa bloqueia restauração");
            Check(File.ReadAllText(f.Existing) == "external-edit" && File.Exists(f.Added), "Pré-validação impede restauração parcial em conflito");
            File.WriteAllText(f.Existing, "replacement");
            var backup = Path.Combine(f.Store.Root, "backups", journal.Id, "000000.original");
            File.WriteAllText(backup, "damaged");
            Reject(f.Installer.Restore, "Backup corrompido bloqueia restauração");
            Check(File.ReadAllText(f.Existing) == "replacement" && File.Exists(f.Added), "Backup danificado não sobrescreve o jogo");
            File.WriteAllText(backup, "original");
            File.WriteAllText(Path.Combine(f.Game, "F1_23.exe"), "updated-build");
            Reject(f.Installer.Restore, "Mudança de executável bloqueia mistura de versões");
            File.WriteAllText(Path.Combine(f.Game, "F1_23.exe"), "fake-game");
            f.Installer.Restore();
        }
        using (var f = new Fixture(testRoot))
        {
            f.Runtime.Running = true;
            Reject(() => f.Installer.Apply(f.Game, f.Plan), "Jogo aberto bloqueia aplicação");
            f.Runtime.Running = false;
            f.Installer.Apply(f.Game, f.Plan);
            f.Runtime.Running = true;
            Reject(f.Installer.Restore, "Jogo aberto bloqueia restauração");
            f.Runtime.Running = false;
            f.Installer.Restore();
        }
        using (var f = new Fixture(testRoot))
        {
            var installer = new ModInstaller(f.Store, f.Runtime, _ => 0, _ => { });
            Reject(() => installer.Apply(f.Game, f.Plan), "Espaço insuficiente bloqueia antes de escrever");
            Check(File.ReadAllText(f.Existing) == "original" && installer.GetPending() is null, "Sem espaço: nenhum arquivo modificado");
            File.WriteAllText(Path.Combine(f.Mod.Directory, "content", "existing.erp"), "tampered");
            Reject(() => f.Installer.Apply(f.Game, f.Plan), "Mod alterado na biblioteca é rejeitado novamente");
        }
        using (var f = new Fixture(testRoot))
        {
            var source = Path.Combine(f.Mod.Directory, "content", "existing.erp");
            var alias = f.Mod with { Manifest = f.Mod.Manifest with { Id = "different" } };
            Reject(() => f.Installer.Apply(f.Game, new([f.Mod, alias], [])), "Plano com conflitos não pode omitir a lista de conflitos");
            var prefix = f.Mod with { Manifest = f.Mod.Manifest with { Files =
                [f.Mod.Manifest.Files[0] with { Target = "folder" }, f.Mod.Manifest.Files[1] with { Target = "folder/child.erp" }] } };
            Reject(() => f.Installer.Apply(f.Game, new([prefix], [])), "Conflito entre arquivo e pasta é rejeitado");
            var external = Path.Combine(f.Root, "external.erp");
            File.WriteAllText(external, "outside");
            File.Delete(source);
            // Hardlinks are safe because targets are replaced by rename, but symbolic links are refused.
            var linkMade = false;
            try { File.CreateSymbolicLink(source, external); linkMade = true; }
            catch (UnauthorizedAccessException) { }
            catch (IOException ex) when ((ex.HResult & 0xffff) == 1314) { }
            if (linkMade) Reject(() => f.Installer.Apply(f.Game, f.Plan), "Link simbólico na biblioteca é rejeitado");
            else Console.WriteLine("SKIP: link simbólico (Windows sem privilégio para criar symlinks)");
        }
        using (var f = new Fixture(testRoot))
        {
            var outside = Path.Combine(f.Root, "outside");
            Directory.CreateDirectory(outside);
            var link = Path.Combine(f.Game, "linked");
            // Junctions need no developer-mode/symlink privilege on Windows.
            if (OperatingSystem.IsWindows())
            {
                var start = new ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                start.ArgumentList.Add("/c"); start.ArgumentList.Add("mklink"); start.ArgumentList.Add("/J");
                start.ArgumentList.Add(link); start.ArgumentList.Add(outside);
                using var process = Process.Start(start)!;
                process.WaitForExit();
                Check(process.ExitCode == 0, "Junction de teste criada");
                try
                {
                    var linked = f.Mod with { Manifest = f.Mod.Manifest with { Files = [f.Mod.Manifest.Files[0] with { Target = "linked/data.erp" }] } };
                    Reject(() => f.Installer.Apply(f.Game, new([linked], [])), "Junction no destino é rejeitada");
                    Check(!File.Exists(Path.Combine(outside, "data.erp")), "Nenhuma escrita fora do jogo");
                }
                finally { Directory.Delete(link); }
            }
        }
        using (var f = new Fixture(testRoot))
        {
            await new GameSession(f.Installer, f.Runtime).ApplyAndPlayAsync(f.Game, f.Plan, GameLaunchMode.Steam, _ => { });
            Check(f.Runtime.Launched && f.Runtime.Mode == GameLaunchMode.Steam && File.ReadAllText(f.Existing) == "original"
                  && f.Installer.GetPending() is null, "Sessão aplica, inicia, acompanha e restaura");
        }
        using (var f = new Fixture(testRoot))
        {
            f.Runtime.LaunchFails = true;
            await RejectAsync(() => new GameSession(f.Installer, f.Runtime).ApplyAndPlayAsync(f.Game, f.Plan, GameLaunchMode.Executable, _ => { }),
                "Falha ao iniciar restaura os originais");
            Check(File.ReadAllText(f.Existing) == "original" && f.Installer.GetPending() is null, "Rollback na falha de inicialização");
        }
        using (var f = new Fixture(testRoot))
        {
            f.Runtime.ObserveGame = false;
            await RejectAsync(() => new GameSession(f.Installer, f.Runtime).ApplyAndPlayAsync(f.Game, f.Plan, GameLaunchMode.Steam, _ => { }),
                "Timeout de inicialização é reportado");
            Check(f.Installer.GetPending()?.State == InstallationState.LaunchRequested && File.ReadAllText(f.Existing) == "replacement",
                "Inicialização atrasada mantém mods e backups até decisão explícita");
            f.Installer.Restore();
            Check(File.ReadAllText(f.Existing) == "original", "Restauração manual após cancelar inicialização pendente");
        }
    }

    public static void CrashWorker(string mode, string root)
    {
        var store = new LauncherStore(Path.Combine(root, "store"));
        var hook = mode == "--crash-apply" ? InstallCheckpoint.FileReplaced : InstallCheckpoint.FileRestored;
        var code = mode == "--crash-apply" ? 73 : 74;
        var installer = new ModInstaller(store, new FakeRuntime(), _ => long.MaxValue, step =>
        {
            if (step == hook) Environment.Exit(code); // No finally blocks, rollback or graceful shutdown.
        });
        if (mode == "--crash-restore") installer.Restore();
        else
        {
            var library = store.LoadLibrary();
            installer.Apply(Path.Combine(root, "game"), InstallPlanner.Create(library, new("Crash", library.Select(m => m.Manifest.Id).ToList())));
        }
        throw new Exception("Worker não atingiu o ponto de interrupção.");
    }

    private static void RunCrashWorker(string mode, string root, int expectedCode)
    {
        var executable = Environment.ProcessPath ?? throw new Exception("Caminho do processo indisponível.");
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true };
        if (Path.GetFileNameWithoutExtension(executable).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(typeof(InstallationTests).Assembly.Location);
        start.ArgumentList.Add(mode);
        start.ArgumentList.Add(root);
        using var process = Process.Start(start)!;
        if (!process.WaitForExit(15_000))
        {
            process.Kill(true);
            throw new Exception("Worker de interrupção excedeu o tempo limite.");
        }
        Check(process.ExitCode == expectedCode, $"Processo de teste terminou abruptamente: {mode}");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        Console.WriteLine($"PASS: {message}");
    }
    private static void Reject(Action action, string message)
    {
        try { action(); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException or AggregateException)
        { Console.WriteLine($"PASS: {message}"); return; }
        throw new Exception($"Falha: {message}");
    }
    private static async Task RejectAsync(Func<Task> action, string message)
    {
        try { await action(); }
        catch (Exception ex) when (ex is IOException or TimeoutException or InvalidOperationException)
        { Console.WriteLine($"PASS: {message}"); return; }
        throw new Exception($"Falha: {message}");
    }

    private sealed class FakeRuntime : IGameRuntime
    {
        public bool Running { get; set; }
        public bool Launched { get; private set; }
        public bool LaunchFails { get; set; }
        public bool ObserveGame { get; set; } = true;
        public GameLaunchMode Mode { get; private set; }
        public bool IsRunning => Running;
        public void Launch(string game, GameLaunchMode mode)
        {
            if (LaunchFails) throw new IOException("Simulated startup failure");
            Launched = true;
            Mode = mode;
        }
        public Task<bool> WaitForExitAsync(Action onStarted, CancellationToken cancellationToken = default)
        {
            if (!ObserveGame) return Task.FromResult(false);
            Running = true;
            onStarted();
            Running = false;
            return Task.FromResult(true);
        }
    }

    private sealed class Fixture : IDisposable
    {
        public string Root { get; }
        public string Game { get; }
        public string Existing => Path.Combine(Game, "assets", "existing.erp");
        public string Added => Path.Combine(Game, "assets", "new.erp");
        public LauncherStore Store { get; }
        public FakeRuntime Runtime { get; } = new();
        public InstalledMod Mod { get; }
        public InstallPlan Plan => InstallPlanner.Create([Mod], new("Test", [Mod.Manifest.Id]));
        public ModInstaller Installer { get; }
        public Fixture(string parent)
        {
            Root = Path.Combine(parent, Guid.NewGuid().ToString("N"));
            Game = Path.Combine(Root, "game");
            Directory.CreateDirectory(Path.Combine(Game, "assets"));
            File.WriteAllText(Path.Combine(Game, "F1_23.exe"), "fake-game");
            File.WriteAllText(Existing, "original");
            Store = new LauncherStore(Path.Combine(Root, "store"));
            var modDir = Path.Combine(Store.LibraryDirectory, "test.mod");
            Directory.CreateDirectory(Path.Combine(modDir, "content"));
            File.WriteAllText(Path.Combine(modDir, "content", "existing.erp"), "replacement");
            File.WriteAllText(Path.Combine(modDir, "content", "new.erp"), "new-file");
            string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
            Mod = new(new(1, "test.mod", "Test", "Tests", "1", "f1-23", "",
                [new("content/existing.erp", "assets/existing.erp", Hash("replacement")),
                 new("content/new.erp", "assets/new.erp", Hash("new-file"))]), modDir);
            File.WriteAllText(Path.Combine(modDir, "manifest.json"), JsonSerializer.Serialize(Mod.Manifest, LauncherStore.Json));
            Installer = new ModInstaller(Store, Runtime);
        }
        public ModInstaller WithHook(Action<InstallCheckpoint> hook) => new(Store, Runtime, _ => long.MaxValue, hook);
        public void Dispose() => Directory.Delete(Root, true);
    }
}

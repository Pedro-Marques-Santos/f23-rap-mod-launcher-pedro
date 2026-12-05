using System.Security.Cryptography;
using System.Text.Json;
using F123Launcher.Core;
using F123Launcher.Infrastructure;

internal static class LibraryTests
{
    public static void Run(string parent)
    {
        var root = Path.Combine(parent, "library-" + Guid.NewGuid().ToString("N"));
        var store = new LauncherStore(Path.Combine(root, "data"));
        var installer = new ModInstaller(store, new IdleRuntime());
        var service = new ModLibraryService(store, installer);
        var first = Create("test.first");
        var second = Create("test.second");
        store.SaveProfiles([new("Previous", [first.Manifest.Id]), new("Empty", []), new("Other", [second.Manifest.Id])]);
        Check(store.LoadSelection().ModIds.SequenceEqual([first.Manifest.Id]), "Migração recupera uma seleção antiga sem combinar perfis");
        store.SaveSelection(new([]));
        Check(new LauncherStore(store.Root).LoadSelection().ModIds.Count == 0, "Seleção vazia persiste sem reativar perfil antigo");
        store.SaveSelection(new([first.Manifest.Id, second.Manifest.Id]));
        var game = Path.Combine(root, "game");
        Directory.CreateDirectory(Path.Combine(game, "assets"));
        File.WriteAllText(Path.Combine(game, "F1_23.exe"), "fake");
        File.WriteAllText(Path.Combine(game, "assets", "test.first.erp"), "original");
        installer.Apply(game, InstallPlanner.Create([first], new("Test", [first.Manifest.Id])));
        Reject(() => service.Remove(first.Manifest.Id), "Remoção bloqueada com instalação pendente");
        Check(Directory.Exists(first.Directory) && store.LoadSelection().ModIds.Contains(first.Manifest.Id), "Bloqueio conserva biblioteca e seleção");
        installer.Restore();
        Check(service.Remove(first.Manifest.Id), "Mod removido após restauração");
        Check(!Directory.Exists(first.Directory) && store.LoadSelection().ModIds.SequenceEqual([second.Manifest.Id]), "Remoção atualiza seleção e preserva outro mod");
        Check(File.ReadAllText(Path.Combine(game, "assets", "test.first.erp")) == "original"
              && Directory.EnumerateFiles(installer.BackupsDirectory, "*.original", SearchOption.AllDirectories).Any(), "Remoção preserva jogo e backups");
        Reject(() => service.Remove("../outside"), "ID fora da biblioteca não é removido");
        Check(service.Remove(second.Manifest.Id) && store.LoadLibrary().Count == 0 && store.LoadSelection().ModIds.Count == 0,
            "Remover último mod permite seleção vazia");
        Check(store.LoadProfiles().Count == 3, "Perfis legados permanecem preservados em disco");
        var emptyStore = new LauncherStore(Path.Combine(root, "empty-data"));
        emptyStore.SaveProfiles([new("First", []), new("Older setup", [first.Manifest.Id])]);
        Check(emptyStore.LoadSelection().ModIds.Count == 0, "Migração não reativa mods de outro perfil quando o primeiro está vazio");

        // A settings write failure must put the intact directory back into the library.
        var third = Create("test.third");
        store.SaveSelection(new([third.Manifest.Id]));
        Directory.CreateDirectory(Path.Combine(store.Root, "selection.json.writing"));
        try { service.Remove(third.Manifest.Id); throw new Exception("Expected write failure"); }
        catch (UnauthorizedAccessException) { }
        catch (IOException) { }
        Check(Directory.Exists(third.Directory) && store.LoadSelection().ModIds.Contains(third.Manifest.Id), "Falha ao salvar seleção desfaz a remoção da pasta");
        if (OperatingSystem.IsWindows())
        {
            var outside = Path.Combine(root, "outside");
            Directory.CreateDirectory(outside);
            var protectedFile = Path.Combine(outside, "keep.txt");
            File.WriteAllText(protectedFile, "keep");
            var junction = Path.Combine(third.Directory, "linked");
            var start = new System.Diagnostics.ProcessStartInfo("cmd.exe")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            foreach (var arg in new[] { "/c", "mklink", "/J", junction, outside }) start.ArgumentList.Add(arg);
            using var process = System.Diagnostics.Process.Start(start)!;
            process.WaitForExit();
            Check(process.ExitCode == 0, "Junction de biblioteca criada para teste");
            try
            {
                Reject(() => service.Remove(third.Manifest.Id), "Remoção rejeita junction dentro do mod");
                Check(File.ReadAllText(protectedFile) == "keep" && Directory.Exists(third.Directory), "Remoção não alcança arquivos fora do mod");
            }
            finally { Directory.Delete(junction); }
        }

        InstalledMod Create(string id)
        {
            var directory = Path.Combine(store.LibraryDirectory, id);
            Directory.CreateDirectory(Path.Combine(directory, "content"));
            var path = Path.Combine(directory, "content", "mod.erp");
            File.WriteAllText(path, "mod");
            var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
            var manifest = new ModManifest(1, id, id, "Tests", "1", "f1-23", "", [new("content/mod.erp", $"assets/{id}.erp", hash)]);
            File.WriteAllText(Path.Combine(directory, "manifest.json"), JsonSerializer.Serialize(manifest, LauncherStore.Json));
            return new(manifest, directory);
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        Console.WriteLine("PASS: " + message);
    }
    private static void Reject(Action action, string message)
    {
        try { action(); }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException)
        { Console.WriteLine("PASS: " + message); return; }
        throw new Exception(message);
    }
    private sealed class IdleRuntime : IGameRuntime
    {
        public bool IsRunning => false;
        public void Launch(string gameDirectory, GameLaunchMode mode) => throw new NotSupportedException();
        public Task<bool> WaitForExitAsync(Action onStarted, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}

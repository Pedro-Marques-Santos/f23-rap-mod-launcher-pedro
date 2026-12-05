using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using F123Launcher.Core;
using F123Launcher.Infrastructure;

if (args.Length == 2 && args[0] is "--crash-apply" or "--crash-restore")
{
    InstallationTests.CrashWorker(args[0], args[1]);
    return;
}

var root = Path.Combine(Path.GetTempPath(), "F123LauncherTests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    var store = new LauncherStore(Path.Combine(root, "data"));
    var payload = Encoding.UTF8.GetBytes("synthetic mod payload");
    var hash = Convert.ToHexString(SHA256.HashData(payload));
    var mod = new ModManifest(1, "demo.paint", "Demo", "Tests", "1.0.0", "f1-23", "",
        [new("content/demo.erp", "2023_asset_groups/demo.erp", hash)]);
    var zip = Package("valid.zip", mod);
    var imported = new ModImporter(store).Import(zip);
    Assert(File.ReadAllBytes(Path.Combine(imported.Directory, "content", "demo.erp")).SequenceEqual(payload), "Payload importado");
    Assert(store.LoadLibrary().Count == 1, "Biblioteca persistida");
    ExpectInvalid(() => new ModImporter(store).Import(zip), "Importação duplicada rejeitada");
    foreach (var path in new[] { "../outside.erp", "C:/outside.erp", "a\\b.erp", "a/CON.erp", "a/file.erp.", "a//b.erp" })
        ExpectInvalid(() => ManifestValidator.ValidateRelativePath(path), $"Caminho rejeitado: {path}");
    var second = new InstalledMod(mod with { Id = "demo.second" }, root);
    Assert(InstallPlanner.Create([imported, second], new("Conflict", [mod.Id, second.Manifest.Id])).Conflicts.Count == 1,
        "Conflito entre mods detectado");
    Assert(InstallPlanner.Create([imported], new("Single", [mod.Id])).CanApply, "Perfil sem conflito");
    ExpectInvalid(() => InstallPlanner.Create([imported], new("Missing", ["missing"])), "Mod ausente rejeitado");
    var damaged = mod with { Id = "demo.bad", Files = [mod.Files[0] with { Sha256 = new string('0', 64) }] };
    ExpectInvalid(() => new ModImporter(store).Import(Package("bad.zip", damaged)), "Hash divergente rejeitado");
    Assert(store.LoadLibrary().Count == 1, "Falha não publica mod parcial");
    var traversal = Package("traversal.zip", mod with { Id = "demo.traversal" }, "../outside.erp");
    ExpectInvalid(() => new ModImporter(store).Import(traversal), "ZIP traversal rejeitado");
    store.SaveProfiles([new("Minha temporada", [mod.Id])]);
    Assert(store.LoadProfiles()[0].ModIds.Single() == mod.Id, "Perfil persistido");
    store.SaveSettings(new("C:\\FakeGame"));
    Assert(store.LoadSettings().GameDirectory == "C:\\FakeGame", "Configuração persistida");
    if (args.Length > 0)
        Assert(new ModImporter(store).Import(args[0]).Manifest.Id == "example.demo", "Pacote gerado pelo PowerShell importado");
    await InstallationTests.RunAsync(root);
    LibraryTests.Run(root);
    Console.WriteLine("Todos os testes passaram. Nenhuma instalação real foi utilizada.");

    string Package(string name, ModManifest manifest, string? extra = null)
    {
        var path = Path.Combine(root, name);
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        using (var writer = new StreamWriter(archive.CreateEntry("manifest.json").Open()))
            writer.Write(JsonSerializer.Serialize(manifest, LauncherStore.Json));
        using (var output = archive.CreateEntry("content/demo.erp").Open()) output.Write(payload);
        if (extra is not null) { using var output = archive.CreateEntry(extra).Open(); output.Write(payload); }
        return path;
    }
}
finally { Directory.Delete(root, true); }

static void Assert(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    Console.WriteLine($"PASS: {message}");
}
static void ExpectInvalid(Action action, string message)
{
    try { action(); }
    catch (InvalidDataException) { Console.WriteLine($"PASS: {message}"); return; }
    throw new Exception($"Falha: {message}");
}

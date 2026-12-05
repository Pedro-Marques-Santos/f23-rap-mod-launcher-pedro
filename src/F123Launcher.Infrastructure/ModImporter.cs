using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using F123Launcher.Core;

namespace F123Launcher.Infrastructure;

public sealed class ModImporter(LauncherStore store)
{
    // Limit extraction to 2 GiB of declared, uncompressed data.
    private const long MaximumBytes = 2L * 1024 * 1024 * 1024;

    public InstalledMod Import(string zipPath)
    {
        using var archive = ZipFile.OpenRead(zipPath);
        if (archive.Entries.Count > 20_000) throw new InvalidDataException("Pacote com entradas demais.");
        var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        long total = 0;
        foreach (var entry in archive.Entries)
        {
            var entryPath = entry.FullName.TrimEnd('/');
            ManifestValidator.ValidateRelativePath(entryPath);
            if (entry.FullName.EndsWith('/')) continue;
            if (!entries.TryAdd(entryPath, entry)) throw new InvalidDataException("Entrada repetida no ZIP.");
            total = checked(total + entry.Length);
            if (total > MaximumBytes) throw new InvalidDataException("Pacote excede 2 GiB.");
        }
        if (!entries.TryGetValue("manifest.json", out var manifestEntry) || manifestEntry.Length > 1024 * 1024)
            throw new InvalidDataException("manifest.json ausente ou maior que 1 MiB.");
        using var stream = manifestEntry.Open();
        var manifest = JsonSerializer.Deserialize<ModManifest>(stream, LauncherStore.Json)
            ?? throw new InvalidDataException("Manifesto vazio.");
        ManifestValidator.Validate(manifest);
        var destination = Path.Combine(store.LibraryDirectory, manifest.Id);
        if (Directory.Exists(destination)) throw new InvalidDataException("Mod já importado. Atualizações serão suportadas em outra etapa.");
        var staging = Path.Combine(store.LibraryDirectory, ".import-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            foreach (var file in manifest.Files)
            {
                if (!entries.TryGetValue(file.Source, out var entry))
                    throw new InvalidDataException($"Arquivo ausente: {file.Source}");
                var output = Path.Combine(staging, file.Source.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(output)!);
                // Extract as regular files only; ZIP attributes cannot create symbolic links.
                using (var source = entry.Open())
                using (var target = File.Create(output)) source.CopyTo(target);
                using var extracted = File.OpenRead(output);
                var actual = Convert.ToHexString(SHA256.HashData(extracted));
                if (!actual.Equals(file.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"SHA-256 divergente: {file.Source}");
            }
            File.WriteAllText(Path.Combine(staging, "manifest.json"), JsonSerializer.Serialize(manifest, LauncherStore.Json));
            Directory.Move(staging, destination);
            return new InstalledMod(manifest, destination);
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }
    }
}

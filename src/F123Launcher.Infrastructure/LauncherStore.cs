using System.Text.Json;
using F123Launcher.Core;

namespace F123Launcher.Infrastructure;

public sealed class LauncherStore
{
    public static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    public string Root { get; }
    public string LibraryDirectory => Path.Combine(Root, "mods");
    public LauncherStore(string? root = null)
    {
        Root = root ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "F123Launcher", "data");
        Directory.CreateDirectory(LibraryDirectory);
    }

    public LauncherSettings LoadSettings() => Read<LauncherSettings>("settings.json") ?? new(null);
    public void SaveSettings(LauncherSettings settings) => Write("settings.json", settings);
    public List<ModProfile> LoadProfiles() => Read<List<ModProfile>>("profiles.json") ?? [new("Meu primeiro perfil", [])];
    public void SaveProfiles(List<ModProfile> profiles) => Write("profiles.json", profiles);

    public List<InstalledMod> LoadLibrary() => Directory.EnumerateDirectories(LibraryDirectory)
        .Where(d => !Path.GetFileName(d).StartsWith('.'))
        .Select(d =>
        {
            var manifest = JsonSerializer.Deserialize<ModManifest>(File.ReadAllText(Path.Combine(d, "manifest.json")), Json)
                ?? throw new InvalidDataException($"Manifesto vazio: {d}");
            ManifestValidator.Validate(manifest);
            return new InstalledMod(manifest, d);
        }).OrderBy(m => m.Manifest.Name).ToList();

    private T? Read<T>(string name)
    {
        var path = Path.Combine(Root, name);
        return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) : default;
    }

    private void Write<T>(string name, T value)
    {
        var path = Path.Combine(Root, name);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(value, Json));
        File.Move(temporary, path, true);
    }
}

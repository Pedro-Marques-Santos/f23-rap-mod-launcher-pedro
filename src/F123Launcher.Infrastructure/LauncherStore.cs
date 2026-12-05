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

    public ModSelection LoadSelection()
    {
        var saved = Read<ModSelection>("selection.json");
        if (saved is not null)
        {
            if (saved.ModIds is null) throw new InvalidDataException("Seleção de mods inválida.");
            return saved;
        }
        // Preserve legacy profiles on disk; recover one selection without combining conflicting setups.
        var legacy = LoadProfiles().FirstOrDefault();
        var selection = new ModSelection(legacy?.ModIds.ToList() ?? []);
        SaveSelection(selection);
        return selection;
    }

    public void SaveSelection(ModSelection selection)
    {
        if (selection.ModIds is null || selection.ModIds.Any(string.IsNullOrWhiteSpace))
            throw new InvalidDataException("Seleção de mods inválida.");
        SafeFiles.WriteJson(Path.Combine(Root, "selection.json"),
            new ModSelection(selection.ModIds.Distinct(StringComparer.OrdinalIgnoreCase).ToList()));
    }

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

namespace F123Launcher.Core;

public sealed record ModFile(string Source, string Target, string Sha256);

public sealed record ModManifest(
    int SchemaVersion, string Id, string Name, string Author, string Version,
    string Game, string Description, List<ModFile> Files);

public sealed record InstalledMod(ModManifest Manifest, string Directory);
public sealed record ModProfile(string Name, List<string> ModIds);
public sealed record ModSelection(List<string> ModIds);
public enum GameLaunchMode { Executable, Steam }
public sealed record LauncherSettings(string? GameDirectory, GameLaunchMode LaunchMode = GameLaunchMode.Executable);
public sealed record FileConflict(string Target, IReadOnlyList<string> ModIds);
public sealed record InstallPlan(IReadOnlyList<InstalledMod> Mods, IReadOnlyList<FileConflict> Conflicts)
{
    public bool CanApply => Mods.Count > 0 && Conflicts.Count == 0;
}

namespace F123Launcher.Infrastructure;

public enum InstallationState { Prepared, Applying, Applied, LaunchRequested, Running, Restoring, Restored }

public sealed record InstallationFile(
    string Target, string? OriginalHash, string ModHash, long ModLength,
    bool WriteStarted = false, bool Restored = false);

public sealed record InstallationJournal(
    int SchemaVersion, string Id, string GameDirectory, string ExecutableHash,
    DateTimeOffset CreatedAt, InstallationState State, List<InstallationFile> Files);

public sealed record InstallationPreview(int FileCount, int ExistingFiles, long ModBytes);

internal enum InstallCheckpoint { JournalSaved, FileReplaced, BeforeRestore, FileRestored }

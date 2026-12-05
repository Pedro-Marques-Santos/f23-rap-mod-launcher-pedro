using F123Launcher.Core;

namespace F123Launcher.Infrastructure;

public sealed class ModLibraryService(LauncherStore store, ModInstaller installer)
{
    /// <returns>True when the removed mod's files were also fully deleted.</returns>
    public bool Remove(string id)
    {
        var lockPath = Path.Combine(store.Root, "installation.lock");
        SafeFiles.RejectLinks(lockPath);
        using var operation = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        if (installer.GetPending() is not null)
            throw new InvalidOperationException("Restaure os arquivos do jogo antes de remover mods da biblioteca.");
        var mod = store.LoadLibrary().SingleOrDefault(m => m.Manifest.Id.Equals(id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException("Mod não encontrado na biblioteca.");
        var directory = SafeFiles.Root(Path.Combine(store.LibraryDirectory, mod.Manifest.Id));
        if (!directory.Equals(SafeFiles.Root(mod.Directory), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("A pasta do mod não corresponde ao seu ID.");
        CheckTree(directory);
        var selection = store.LoadSelection();
        var next = new ModSelection(selection.ModIds.Where(value => !value.Equals(mod.Manifest.Id, StringComparison.OrdinalIgnoreCase)).ToList());
        // Rename within the same library first, so a partially deleted directory is never advertised as installed.
        var removed = Path.Combine(store.LibraryDirectory, ".removed-" + Guid.NewGuid().ToString("N"));
        SafeFiles.RejectLinks(removed);
        Directory.Move(directory, removed);
        try { store.SaveSelection(next); }
        catch
        {
            Directory.Move(removed, directory);
            throw;
        }
        try
        {
            CheckTree(removed);
            Directory.Delete(removed, true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            // Selection and library are consistent; keep any remaining files hidden for manual cleanup.
            return false;
        }
    }

    private static void CheckTree(string root)
    {
        SafeFiles.RejectLinks(root);
        foreach (var path in Directory.EnumerateFileSystemEntries(root))
        {
            SafeFiles.RejectLinks(path);
            if (Directory.Exists(path)) CheckTree(path);
        }
    }
}

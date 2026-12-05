using System.Security.Cryptography;
using System.Text.Json;
using F123Launcher.Core;

namespace F123Launcher.Infrastructure;

internal static class SafeFiles
{
    public static string Root(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    public static void RejectLinks(string path)
    {
        for (var current = Path.GetFullPath(path); current is not null; current = Path.GetDirectoryName(current))
        {
            try
            {
                var attributes = File.GetAttributes(current);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException($"Links, junctions e arquivos redirecionados não são aceitos: {current}");
                if (current != Path.GetFullPath(path) && (attributes & FileAttributes.Directory) == 0)
                    throw new InvalidDataException($"Um componente do caminho não é uma pasta: {current}");
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
    }

    public static string Resolve(string root, string relative)
    {
        ManifestValidator.ValidateRelativePath(relative);
        var path = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
        if (!path.StartsWith(Root(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("O caminho sai da pasta permitida.");
        RejectLinks(path);
        if (Directory.Exists(path)) throw new InvalidDataException($"Esperado arquivo, mas há uma pasta: {path}");
        return path;
    }

    public static string Hash(string path)
    {
        RejectLinks(path);
        using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Convert.ToHexString(SHA256.HashData(input));
    }

    public static bool Matches(string path, string? hash) => hash is null
        ? !File.Exists(path) && !Directory.Exists(path)
        : File.Exists(path) && Hash(path).Equals(hash, StringComparison.OrdinalIgnoreCase);

    public static void CopyDurable(string source, string destination)
    {
        RejectLinks(source);
        RejectLinks(destination);
        using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            128 * 1024, FileOptions.WriteThrough);
        input.CopyTo(output);
        output.Flush(true);
    }

    public static void WriteJson<T>(string path, T value)
    {
        RejectLinks(path);
        var temp = path + ".writing";
        RejectLinks(temp);
        using (var output = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None,
                   4096, FileOptions.WriteThrough))
        {
            JsonSerializer.Serialize(output, value, LauncherStore.Json);
            output.Flush(true);
        }
        File.Move(temp, path, true);
    }
}

using System.Text.RegularExpressions;

namespace F123Launcher.Core;

public static partial class ManifestValidator
{
    [GeneratedRegex("^[a-z0-9][a-z0-9._-]{0,79}$")]
    private static partial Regex IdPattern();
    [GeneratedRegex("^[a-fA-F0-9]{64}$")]
    private static partial Regex HashPattern();

    public static void Validate(ModManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        if (manifest.SchemaVersion != 1 || manifest.Game != "f1-23")
            throw new InvalidDataException("Pacote incompatível: esperado schemaVersion 1 e game f1-23.");
        if (manifest.Id is null || !IdPattern().IsMatch(manifest.Id)
            || string.IsNullOrWhiteSpace(manifest.Name) || string.IsNullOrWhiteSpace(manifest.Version)
            || string.IsNullOrWhiteSpace(manifest.Author))
            throw new InvalidDataException("ID, nome, autor ou versão inválidos.");
        if (manifest.Files is not { Count: > 0 })
            throw new InvalidDataException("O mod precisa declarar pelo menos um arquivo.");
        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in manifest.Files)
        {
            if (file is null) throw new InvalidDataException("Arquivo inválido no manifesto.");
            ValidateRelativePath(file.Source);
            ValidateRelativePath(file.Target);
            if (!file.Source.StartsWith("content/", StringComparison.Ordinal))
                throw new InvalidDataException("Os arquivos do pacote devem ficar em content/.");
            if (file.Sha256 is null || !HashPattern().IsMatch(file.Sha256))
                throw new InvalidDataException("SHA-256 inválido.");
            if (!targets.Add(file.Target)) throw new InvalidDataException("Destino repetido no mod.");
            if (new[] { ".exe", ".dll", ".asi", ".bat", ".cmd", ".ps1" }
                .Contains(Path.GetExtension(file.Target), StringComparer.OrdinalIgnoreCase))
                throw new InvalidDataException("Esta versão aceita apenas mods de dados, sem executáveis.");
        }
    }

    public static void ValidateRelativePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Contains('\\') || path.StartsWith('/')
            || path.IndexOfAny([':', '*', '?', '"', '<', '>', '|', '\0']) >= 0)
            throw new InvalidDataException("Caminho relativo inválido; utilize barras /.");
        foreach (var part in path.Split('/'))
        {
            var stem = part.Split('.')[0];
            if (part is "" or "." or ".." || part.EndsWith('.') || part.EndsWith(' ')
                || part.Any(char.IsControl)
                || Regex.IsMatch(stem, "^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])$", RegexOptions.IgnoreCase))
                throw new InvalidDataException("Componente de caminho inválido.");
        }
    }
}

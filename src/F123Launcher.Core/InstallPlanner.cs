namespace F123Launcher.Core;

public static class InstallPlanner
{
    public static InstallPlan Create(IEnumerable<InstalledMod> library, ModProfile profile)
    {
        var byId = library.ToDictionary(m => m.Manifest.Id, StringComparer.OrdinalIgnoreCase);
        var selected = profile.ModIds.Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(id => byId.TryGetValue(id, out var mod) ? mod
                : throw new InvalidDataException($"Mod do perfil não encontrado: {id}")).ToList();
        foreach (var mod in selected) ManifestValidator.Validate(mod.Manifest);
        var conflicts = selected.SelectMany(mod => mod.Manifest.Files.Select(file =>
                (file.Target, mod.Manifest.Id)))
            .GroupBy(f => f.Target, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => new FileConflict(g.Key, g.Select(f => f.Id).ToList())).ToList();
        return new InstallPlan(selected, conflicts);
    }
}

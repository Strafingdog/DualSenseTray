namespace DualSenseTray.Core.Platform;

/// <summary>One entry from Windows' installed-programs list (the Uninstall registry keys).</summary>
public sealed record InstalledProgram(string? DisplayName, string? InstallLocation);

/// <summary>Finds Sony's PlayStation Accessories app without relying on a single hard-coded folder.</summary>
public static class PsAccessoriesLocator
{
    public const string ExeName = "PlayStationAccessories.exe";

    /// <summary>
    /// The installed exe, from the installed-programs list first, then Sony's usual folder; null if not installed.
    /// Only locations inside <paramref name="trustedRoots"/> (Program Files) count: anything else could be planted by
    /// another program, and network paths are never touched (checking one would send the user's login to that server).
    /// </summary>
    public static string? Find(IEnumerable<InstalledProgram> installed, Func<string, bool> fileExists, string usualPath,
        IReadOnlyList<string> trustedRoots)
    {
        foreach (var p in installed)
        {
            if (p.DisplayName is not { } name || string.IsNullOrWhiteSpace(p.InstallLocation)) continue;
            if (!name.Contains("PlayStation", StringComparison.OrdinalIgnoreCase)
                || !name.Contains("Accessories", StringComparison.OrdinalIgnoreCase)) continue;
            string exe = Path.Combine(p.InstallLocation.Trim().Trim('"'), ExeName);
            if (IsTrusted(exe, trustedRoots) && fileExists(exe)) return exe;
        }
        return IsTrusted(usualPath, trustedRoots) && fileExists(usualPath) ? usualPath : null;
    }

    private static bool IsTrusted(string path, IReadOnlyList<string> trustedRoots)
    {
        if (path.StartsWith(@"\\", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal)) return false;
        if (!Path.IsPathFullyQualified(path)) return false;
        string full = Path.GetFullPath(path);
        return trustedRoots.Any(root => !string.IsNullOrEmpty(root)
            && full.StartsWith(Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
    }
}

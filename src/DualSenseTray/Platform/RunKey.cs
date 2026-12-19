using System.IO;
using Microsoft.Win32;

namespace DualSenseTray.Platform;

/// <summary>"Start with Windows" through the per-user Run key (no admin needed).</summary>
public static class RunKey
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "DualSenseTray";

    public static string CommandFor(string exePath) => $"\"{exePath}\"";

    /// <summary>
    /// At startup, only claim the entry if it's missing or already ours: a dev build or a second copy elsewhere must
    /// not steal the installed copy's startup entry.
    /// </summary>
    public static bool ShouldTakeOverOnStartup(string? existingCommand, string exePath)
    {
        if (string.IsNullOrWhiteSpace(existingCommand)) return true;
        string existing = existingCommand.Trim().Trim('"');
        try
        {
            return string.Equals(Path.GetFullPath(existing), Path.GetFullPath(exePath), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;   // a malformed entry isn't ours to overwrite
        }
    }

    public static string? Current()
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
        return key?.GetValue(ValueName) as string;
    }

    public static void Apply(bool enabled, string exePath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath, writable: true);
        if (enabled) key.SetValue(ValueName, CommandFor(exePath));
        else key.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}

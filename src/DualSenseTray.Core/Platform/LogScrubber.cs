namespace DualSenseTray.Core.Platform;

/// <summary>Keeps the Windows username out of the log (people paste logs into bug reports).</summary>
public static class LogScrubber
{
    public static string Scrub(string message, string userProfile) =>
        string.IsNullOrEmpty(userProfile) ? message : message.Replace(userProfile, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
}

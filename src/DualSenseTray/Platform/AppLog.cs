using System.IO;
using DualSenseTray.Core.Platform;

namespace DualSenseTray.Platform;

/// <summary>
/// A small text log of connection changes and errors in %LOCALAPPDATA%\DualSenseTray\app.log (trimmed at 256 KB), with the
/// user's profile path replaced by %USERPROFILE% so a pasted log doesn't reveal the Windows username.
/// </summary>
public static class AppLog
{
    private static readonly object Gate = new();

    /// <summary>Settings, learned timings and warning state (roaming: they follow the user).</summary>
    public static string Folder { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DualSenseTray");

    /// <summary>The log stays on this PC (local, not roaming).</summary>
    public static string DefaultFolder { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DualSenseTray");

    private static string _logFolder = DefaultFolder;
    private static string FilePath => Path.Combine(_logFolder, "app.log");

    /// <summary>Sends log lines to another folder until disposed (tests use this to keep off the real log).</summary>
    public static IDisposable RedirectTo(string folder)
    {
        lock (Gate)
        {
            string previous = _logFolder;
            _logFolder = folder;
            return new Restore(() => { lock (Gate) _logFolder = previous; });
        }
    }

    public static void Write(string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(_logFolder);
                var info = new FileInfo(FilePath);
                if (info.Exists && info.Length > 256 * 1024) info.Delete();
                string line = LogScrubber.Scrub(message, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private sealed class Restore(Action undo) : IDisposable
    {
        public void Dispose() => undo();
    }
}

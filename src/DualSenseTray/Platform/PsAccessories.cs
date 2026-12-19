using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using DualSenseTray.Core.Platform;
using Microsoft.Win32;

namespace DualSenseTray.Platform;

/// <summary>Finds and opens Sony's PlayStation Accessories app (used for firmware updates).</summary>
public static class PsAccessories
{
    /// <summary>Where Sony's installer normally puts it; only a fallback after the installed-programs list.</summary>
    private const string UsualPath = @"C:\Program Files\Sony\PlayStationAccessories\" + PsAccessoriesLocator.ExeName;
    private const string ProcessName = "PlayStationAccessories";
    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";
    private static readonly TimeSpan CacheFor = TimeSpan.FromSeconds(30);

    private static (string? Path, DateTime At)? _cache;

    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hwnd);
    private const int SW_RESTORE = 9;

    public static bool IsInstalled => Locate() is not null;

    /// <summary>The installed exe, or null. Looked up at most every 30 s (the panel asks on every refresh).</summary>
    public static string? Locate()
    {
        if (_cache is { } c && DateTime.UtcNow - c.At < CacheFor) return c.Path;
        string? path = PsAccessoriesLocator.Find(InstalledPrograms(), File.Exists, UsualPath, ProgramFilesFolders());
        _cache = (path, DateTime.UtcNow);
        return path;
    }

    /// <summary>Brings a running copy forward, or starts it. Never throws: the tray app must survive whatever Sony's app does.</summary>
    public static bool TryOpen() => TryOpen(Locate() ?? UsualPath, ProcessName);

    public static bool TryOpen(string exePath, string processName)
    {
        try
        {
            var running = Process.GetProcessesByName(processName).FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);
            if (running is not null)
            {
                ShowWindow(running.MainWindowHandle, SW_RESTORE);
                SetForegroundWindow(running.MainWindowHandle);
                return true;
            }
            if (!File.Exists(exePath)) return false;
            using var started = Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true });
            return started is not null;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or IOException)
        {
            AppLog.Write("could not open PlayStation Accessories: " + e.Message);
            return false;
        }
    }

    /// <summary>Only Program Files counts: those folders need admin rights to write, unlike anything a program could plant.</summary>
    private static string[] ProgramFilesFolders() =>
        new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) }
            .Where(p => !string.IsNullOrEmpty(p)).ToArray();

    /// <summary>Machine-wide entries only (HKLM needs admin rights to change; HKCU entries could be written by any program).</summary>
    private static IEnumerable<InstalledProgram> InstalledPrograms()
    {
        var found = new List<InstalledProgram>();
        foreach (var (hive, view) in new[] { (RegistryHive.LocalMachine, RegistryView.Registry64), (RegistryHive.LocalMachine, RegistryView.Registry32) })
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(hive, view);
                using var uninstall = root.OpenSubKey(UninstallKey);
                if (uninstall is null) continue;
                foreach (string name in uninstall.GetSubKeyNames())
                {
                    using var entry = uninstall.OpenSubKey(name);
                    if (entry is null) continue;
                    found.Add(new InstalledProgram(entry.GetValue("DisplayName") as string, entry.GetValue("InstallLocation") as string));
                }
            }
            catch (Exception e) when (e is SecurityException or UnauthorizedAccessException or IOException) { }
        }
        return found;
    }
}

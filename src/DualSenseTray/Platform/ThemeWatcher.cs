using DualSenseTray.Core.Platform;
using Microsoft.Win32;

namespace DualSenseTray.Platform;

/// <summary>Reads Windows' system light/dark setting (the one that colours the taskbar). Changes arrive via NotifyIconHost.ThemeChanged.</summary>
public static class ThemeWatcher
{
    public static Theme Current() => ThemeReader.FromSystemUsesLightTheme(Registry.GetValue(
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", null));
}

namespace DualSenseTray.Core.Platform;

public enum Theme { Dark, Light }

public static class ThemeReader
{
    /// <summary>Maps the SystemUsesLightTheme registry DWORD (taskbar colour) to a theme; anything but 1 is dark.</summary>
    public static Theme FromSystemUsesLightTheme(object? registryValue) =>
        registryValue is int i && i == 1 ? Theme.Light : Theme.Dark;
}

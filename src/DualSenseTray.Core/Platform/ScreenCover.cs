namespace DualSenseTray.Core.Platform;

/// <summary>Whether a window fills a whole screen (a full-screen game or video), in which case the taskbar is hidden too.</summary>
public static class ScreenCover
{
    public static bool IsFullScreen(RectD window, RectD monitor) =>
        window.Left <= monitor.Left && window.Top <= monitor.Top && window.Right >= monitor.Right && window.Bottom >= monitor.Bottom;
}

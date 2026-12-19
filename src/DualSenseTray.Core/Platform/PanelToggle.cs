namespace DualSenseTray.Core.Platform;

/// <summary>
/// Clicking the tray icon while the panel is open first deactivates (hides) the panel, then delivers the click.
/// That click must not reopen it - unless it's the second half of a double-click on a panel that had only just opened.
/// </summary>
public static class PanelToggle
{
    private static readonly TimeSpan SameClick = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan DoubleClick = TimeSpan.FromMilliseconds(500);

    public static bool ShouldOpen(DateTimeOffset now, DateTimeOffset? openedAt, DateTimeOffset? hiddenAt)
    {
        if (hiddenAt is not { } hidden || now - hidden >= SameClick) return true;
        return openedAt is { } opened && hidden - opened < DoubleClick;
    }
}

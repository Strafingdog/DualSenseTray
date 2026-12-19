namespace DualSenseTray.Core.Platform;

public readonly record struct RectD(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;
    public double Bottom => Top + Height;
}

/// <summary>Where a pop-up goes beside the tray icon, whichever screen edge the taskbar is on. Physical pixels.</summary>
public static class PopupPlacement
{
    public static (double X, double Y) Place(RectD icon, RectD workArea, RectD monitor, double width, double height, double gap = 12)
    {
        double centreX = Clamp(icon.Left + icon.Width / 2 - width / 2, workArea.Left + gap, workArea.Right - width - gap);
        double centreY = Clamp(icon.Top + icon.Height / 2 - height / 2, workArea.Top + gap, workArea.Bottom - height - gap);

        if (workArea.Top > monitor.Top) return (centreX, workArea.Top + gap);                      // taskbar at top
        if (workArea.Left > monitor.Left) return (workArea.Left + gap, centreY);                   // left
        if (workArea.Right < monitor.Right) return (workArea.Right - width - gap, centreY);        // right
        return (centreX, workArea.Bottom - height - gap);                                          // bottom (default)
    }

    /// <summary>
    /// For the floating pill: above it if there's room, otherwise below, centred on it and kept on screen - never on top
    /// of it (a card over the pill would hide it, "unhover" it and flicker).
    /// </summary>
    public static (double X, double Y) NextTo(RectD anchor, RectD workArea, double width, double height, double gap = 8)
    {
        double x = Clamp(anchor.Left + anchor.Width / 2 - width / 2, workArea.Left + gap, workArea.Right - width - gap);
        double above = anchor.Top - gap - height;
        return above >= workArea.Top ? (x, above) : (x, anchor.Bottom + gap);
    }

    private static double Clamp(double v, double min, double max) => Math.Max(min, Math.Min(v, max));
}

namespace DualSenseTray.Core.Platform;

/// <summary>Where the floating battery pill starts, and whether a remembered spot is still on a screen.</summary>
public static class BadgePlacement
{
    private const double Gap = 12;

    /// <summary>Just above the second taskbar, its right edge a little left of that taskbar's clock (or right end).</summary>
    public static (double X, double Y) Default(RectD taskbar, RectD? clock, double width, double height) =>
        ((clock?.Left ?? taskbar.Right) - Gap - width, taskbar.Top - Gap - height);

    /// <summary>True when at least half the pill lies within one screen's work area (e.g. not on an unplugged monitor).</summary>
    public static bool IsVisible(double x, double y, double width, double height, IReadOnlyList<RectD> workAreas)
    {
        double area = width * height;
        foreach (var w in workAreas)
        {
            double overlapW = Math.Min(x + width, w.Right) - Math.Max(x, w.Left);
            double overlapH = Math.Min(y + height, w.Bottom) - Math.Max(y, w.Top);
            if (overlapW > 0 && overlapH > 0 && overlapW * overlapH >= area / 2) return true;
        }
        return false;
    }
}

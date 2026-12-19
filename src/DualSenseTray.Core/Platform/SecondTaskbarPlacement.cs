namespace DualSenseTray.Core.Platform;

/// <summary>Where the battery icon goes on a second taskbar (which, unlike the main one, has no tray area).</summary>
public static class SecondTaskbarPlacement
{
    private const double ButtonMargin = 4;

    /// <summary>
    /// A full-height slot just left of the taskbar's clock (or its right end if there's no clock); null if app
    /// buttons reach that spot or it would fall off the taskbar. Physical pixels.
    /// </summary>
    public static RectD? Slot(RectD taskbar, RectD? clock, IReadOnlyList<RectD> appButtons, double slotWidth = 32, double gap = 8)
    {
        double right = (clock?.Left ?? taskbar.Right) - gap;
        var slot = new RectD(right - slotWidth, taskbar.Top, slotWidth, taskbar.Height);
        if (slot.Left < taskbar.Left) return null;
        foreach (var b in appButtons)
            if (b.Left - ButtonMargin < slot.Right && b.Right + ButtonMargin > slot.Left) return null;
        return slot;
    }
}

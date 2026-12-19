using System.Runtime.InteropServices;
using System.Windows;
using DualSenseTray.Core.Platform;
using static DualSenseTray.Interop.NativeShell;

namespace DualSenseTray.Views;

/// <summary>Puts a pop-up window beside the tray icon on whichever monitor and taskbar edge it's on.</summary>
internal static class PopupPositioner
{
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(IntPtr monitor, int dpiType, out uint dpiX, out uint dpiY);

    /// <summary>The window's content carries its own 12 px shadow margin, which serves as the gap from the taskbar.</summary>
    public static void Place(Window window, FrameworkElement content, RectD iconRect)
    {
        content.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = content.DesiredSize;

        var r = new RECT { Left = (int)iconRect.Left, Top = (int)iconRect.Top, Right = (int)iconRect.Right, Bottom = (int)iconRect.Bottom };
        IntPtr monitor = MonitorFromRect(ref r, MONITOR_DEFAULTTONEAREST);
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        GetMonitorInfo(monitor, ref info);
        double scale = GetDpiForMonitor(monitor, 0, out uint dpi, out _) == 0 && dpi > 0 ? dpi / 96.0 : 1.0;

        var (x, y) = PopupPlacement.Place(iconRect, ToRect(info.rcWork), ToRect(info.rcMonitor),
            size.Width * scale, size.Height * scale, gap: 0);
        window.Left = x / scale;
        window.Top = y / scale;
    }

    private static RectD ToRect(RECT r) => new(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
}

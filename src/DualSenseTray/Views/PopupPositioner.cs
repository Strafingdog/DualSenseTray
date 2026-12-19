using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using DualSenseTray.Core.Platform;
using static DualSenseTray.Interop.NativeShell;

namespace DualSenseTray.Views;

/// <summary>
/// Puts a pop-up beside the icon it came from, in physical pixels. Screens can have different scaling (e.g. 100% and
/// 150%), so the window is first moved onto the right screen, allowed to take on that screen's scaling, then placed.
/// </summary>
internal static class PopupPositioner
{
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    private const uint SWP_NOSIZE = 0x1, SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10;

    /// <summary>Shows the window (if hidden) and places it; the content carries a 12 px margin that serves as the gap.</summary>
    public static void Place(Window window, FrameworkElement content, RectD iconRect, bool floating = false)
    {
        bool wasHidden = !window.IsVisible;
        if (wasHidden)
        {
            window.Opacity = 0;   // don't flash at the old spot while moving
            window.Show();
        }
        IntPtr hwnd = new WindowInteropHelper(window).EnsureHandle();
        var r = new RECT { Left = (int)iconRect.Left, Top = (int)iconRect.Top, Right = (int)iconRect.Right, Bottom = (int)iconRect.Bottom };
        IntPtr target = MonitorFromRect(ref r, MONITOR_DEFAULTTONEAREST);
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        GetMonitorInfo(target, ref info);

        // 1. Onto the target screen (well inside it, so it can't straddle into a neighbour with other scaling), so the
        //    window adopts that screen's scaling. Skipped when it's already there: no needless jump while it's visible.
        if (MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST) != target)
        {
            Move(hwnd, info.rcWork.Left, info.rcWork.Top);
            window.UpdateLayout();
        }

        // 2. Now its size is right for that screen: place it beside the icon.
        double s = VisualTreeHelper.GetDpi(window).DpiScaleX;
        double w = window.ActualWidth * s, h = window.ActualHeight * s;
        var (x, y) = floating
            ? PopupPlacement.NextTo(iconRect, ToRect(info.rcWork), w, h, gap: 0)   // never on top of the pill
            : PopupPlacement.Place(iconRect, ToRect(info.rcWork), ToRect(info.rcMonitor), w, h, gap: 0);
        Move(hwnd, x, y);

        if (wasHidden) window.Opacity = 1;
    }

    private static void Move(IntPtr hwnd, double x, double y) =>
        SetWindowPos(hwnd, IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(y), 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);

    private static RectD ToRect(RECT r) => new(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
}

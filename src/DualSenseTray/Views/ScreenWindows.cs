using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Status;

namespace DualSenseTray.Views;

/// <summary>Shared by the second-taskbar icon and the floating pill: physical-pixel placement, staying on top, mouse events.</summary>
public abstract class ScreenSurfaceWindow : PopupWindow
{
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10;

    public event Action? HoverOpened, HoverClosed, LeftClicked;
    public event Action<int, int>? ContextMenuRequested;

    protected ScreenSurfaceWindow()
    {
        ShowActivated = false;
        AddExStyle(noActivate: true);
        MouseEnter += (_, _) => { if (!SuppressHover) HoverOpened?.Invoke(); };
        MouseLeave += (_, _) => HoverClosed?.Invoke();
        MouseRightButtonUp += (_, e) =>
        {
            var p = PointToScreen(e.GetPosition(this));
            ContextMenuRequested?.Invoke((int)p.X, (int)p.Y);
            e.Handled = true;
        };
    }

    protected bool SuppressHover { get; set; }

    /// <summary>What was last drawn, so an unchanged tick doesn't redraw.</summary>
    public string? DrawnKey { get; set; }

    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);

    /// <summary>Physical pixels per DIP on the screen at a physical point (where a window is about to go).</summary>
    protected static double ScaleAtPoint(double x, double y)
    {
        IntPtr m = MonitorFromPoint(new POINT { X = (int)x, Y = (int)y }, 2);
        return GetDpiForMonitor(m, 0, out uint dpi, out _) == 0 && dpi > 0 ? dpi / 96.0 : 1.0;
    }

    protected void RaiseLeftClicked() => LeftClicked?.Invoke();
    protected void RaiseHoverClosed() => HoverClosed?.Invoke();

    /// <summary>This window's bounds in physical pixels (where the hover card and panel should anchor).</summary>
    public RectD PhysicalBounds
    {
        get
        {
            GetWindowRect(Hwnd, out var r);
            return new RectD(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
        }
    }

    protected IntPtr Hwnd => new WindowInteropHelper(this).EnsureHandle();

    /// <summary>Physical pixels per DIP where this window is now (1.0 at 100% scaling).</summary>
    protected double WindowScale => GetDpiForWindow(Hwnd) is var dpi and > 0 ? dpi / 96.0 : 1.0;

    /// <summary>
    /// Places (and optionally sizes) the window in physical pixels via Windows itself, so it lands exactly right on
    /// any screen whatever its scaling; WPF then follows along.
    /// </summary>
    protected void PlacePhysical(double x, double y, double? width = null, double? height = null)
    {
        if (!IsVisible) Show();
        uint flags = SWP_NOACTIVATE | (width is null ? SWP_NOSIZE : 0);
        // Twice: the first move may carry the window onto a screen with different scaling, which makes WPF resize it.
        for (int pass = 0; pass < 2; pass++)
            SetWindowPos(Hwnd, HWND_TOPMOST, (int)Math.Round(x), (int)Math.Round(y),
                (int)Math.Round(width ?? 0), (int)Math.Round(height ?? 0), flags);
    }

    /// <summary>Back above the taskbar: clicking a taskbar raises it over other always-on-top windows.</summary>
    public void RaiseToTop()
    {
        if (IsVisible) SetWindowPos(Hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }
}

/// <summary>The battery icon laid over a second taskbar, just left of its clock.</summary>
public sealed class TaskbarIconWindow : ScreenSurfaceWindow
{
    private readonly Image _image = new() { Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

    public TaskbarIconWindow()
    {
        SizeToContent = SizeToContent.Manual;
        // A near-invisible fill so the whole slot (not just the icon's pixels) takes the mouse.
        Content = new Grid { Background = new SolidColorBrush(Color.FromArgb(2, 0, 0, 0)), Children = { _image } };
        MouseLeftButtonUp += (_, e) => { RaiseLeftClicked(); e.Handled = true; };
    }

    public void SetIcon(byte[] bgra, int sizePx)
    {
        // Tag the bitmap with this screen's pixel density so WPF shows it 1:1, exactly sizePx pixels.
        double dpi = 96 * VisualTreeHelper.GetDpi(this).DpiScaleX;
        var bmp = BitmapSource.Create(sizePx, sizePx, dpi, dpi, PixelFormats.Bgra32, null, bgra, sizePx * 4);
        bmp.Freeze();
        _image.Source = bmp;
    }

    public void ShowAt(RectD slot) => PlacePhysical(slot.Left, slot.Top, slot.Width, slot.Height);

    [DllImport("user32.dll")] private static extern int GetSystemMetricsForDpi(int index, uint dpi);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);

    /// <summary>The small-icon size for the screen this icon is on (16 at 100%, 24 at 150%).</summary>
    public int IconSizePx => GetSystemMetricsForDpi(49 /* SM_CXSMICON */, GetDpiForWindow(Hwnd) is var d and > 0 ? d : 96);
}

/// <summary>The draggable floating battery pill. A press that moves 4 px or more is a drag; less is a click.</summary>
public sealed class FloatingBadgeWindow : ScreenSurfaceWindow
{
    private const double DragThresholdPx = 4;
    private const double ViewMargin = 10;   // FloatingBadgeView's margin around the pill (room for shadow and ring)

    private readonly FloatingBadgeView _view = new();
    private Point? _pressAt;
    private RectD _pressBounds;
    private bool _dragging;

    /// <summary>The pill was dragged; its new top-left in physical pixels.</summary>
    public event Action<double, double>? Moved;

    public FloatingBadgeWindow()
    {
        Content = _view;
        LostMouseCapture += (_, _) => EndPress();   // e.g. another window grabbed the mouse mid-drag
        MouseLeftButtonDown += (_, e) =>
        {
            _pressAt = PointToScreen(e.GetPosition(this));
            _pressBounds = PhysicalBounds;
            _dragging = false;
            CaptureMouse();
            e.Handled = true;
        };
        MouseMove += (_, e) =>
        {
            if (_pressAt is not { } start) return;
            if (e.LeftButton != MouseButtonState.Pressed) { EndPress(); return; }   // the release happened elsewhere
            var now = PointToScreen(e.GetPosition(this));
            double dx = now.X - start.X, dy = now.Y - start.Y;
            if (!_dragging && (Math.Abs(dx) >= DragThresholdPx || Math.Abs(dy) >= DragThresholdPx))
            {
                _dragging = true;
                SuppressHover = true;
                RaiseHoverClosed();
            }
            if (_dragging) PlacePhysical(_pressBounds.Left + dx, _pressBounds.Top + dy);
        };
        MouseLeftButtonUp += (_, e) =>
        {
            bool pressed = _pressAt is not null, dragged = _dragging;
            EndPress();
            ReleaseMouseCapture();
            if (!pressed) return;
            if (dragged)
            {
                var pill = PillTopLeftPhysical();
                Moved?.Invoke(pill.X, pill.Y);
            }
            else RaiseLeftClicked();
            e.Handled = true;
        };
    }

    public bool IsDragging => _dragging;

    private void EndPress()
    {
        _pressAt = null;
        _dragging = false;
        SuppressHover = false;
    }

    public void Update(BadgeLook look, TrayIconModel icon, Theme theme, bool pulsing) => _view.Show(look, icon, theme, pulsing);

    /// <summary>Places the pill's top-left at a physical point.</summary>
    public void ShowAt(double pillX, double pillY)
    {
        double s = ScaleAtPoint(pillX + 1, pillY + 1);   // the target screen's scale, not wherever the window is now
        PlacePhysical(pillX - ViewMargin * s, pillY - ViewMargin * s);
    }

    /// <summary>Size of the pill itself in physical pixels (for default placement before it's first shown).</summary>
    public (double W, double H) PillSizePhysical()
    {
        _view.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double s = WindowScale;
        return ((_view.DesiredSize.Width - 2 * ViewMargin) * s, (_view.DesiredSize.Height - 2 * ViewMargin) * s);
    }

    private (double X, double Y) PillTopLeftPhysical()
    {
        var b = PhysicalBounds;
        double s = WindowScale;
        return (b.Left + ViewMargin * s, b.Top + ViewMargin * s);
    }
}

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
    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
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

    protected void RaiseLeftClicked() => LeftClicked?.Invoke();
    protected void RaiseHoverClosed() => HoverClosed?.Invoke();

    /// <summary>This window's bounds in physical pixels (where the hover card and panel should anchor).</summary>
    public RectD PhysicalBounds
    {
        get
        {
            double s = Scale;
            return new RectD(Left * s, Top * s, ActualWidth * s, ActualHeight * s);
        }
    }

    /// <summary>Physical pixels per DIP for the monitor at a physical point (1.0 at 100% scaling).</summary>
    protected static double ScaleAt(double x, double y)
    {
        IntPtr m = MonitorFromPoint(new POINT { X = (int)x + 1, Y = (int)y + 1 }, 2);
        return GetDpiForMonitor(m, 0, out uint dpi, out _) == 0 && dpi > 0 ? dpi / 96.0 : 1.0;
    }

    protected double Scale => ScaleAt(Left * 1.0, Top * 1.0);

    protected void MoveToPhysical(double x, double y)
    {
        double s = ScaleAt(x, y);
        Left = x / s;
        Top = y / s;
    }

    /// <summary>Back above the taskbar: clicking a taskbar raises it over other always-on-top windows.</summary>
    public void RaiseToTop()
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero) SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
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
        var bmp = BitmapSource.Create(sizePx, sizePx, 96, 96, PixelFormats.Bgra32, null, bgra, sizePx * 4);
        bmp.Freeze();
        _image.Source = bmp;
        double s = Scale;
        _image.Width = sizePx / s;
        _image.Height = sizePx / s;
    }

    public void ShowAt(RectD slot)
    {
        double s = ScaleAt(slot.Left, slot.Top);
        Width = slot.Width / s;
        Height = slot.Height / s;
        MoveToPhysical(slot.Left, slot.Top);
        if (!IsVisible) Show();
        RaiseToTop();
    }
}

/// <summary>The draggable floating battery pill. A press that moves 4 px or more is a drag; less is a click.</summary>
public sealed class FloatingBadgeWindow : ScreenSurfaceWindow
{
    private const double DragThresholdPx = 4;
    private const double ViewMargin = 10;   // FloatingBadgeView's margin around the pill (room for shadow and ring)

    private readonly FloatingBadgeView _view = new();
    private Point? _pressAt;
    private double _pressLeft, _pressTop;
    private bool _dragging;

    /// <summary>The pill was dragged; its new top-left in physical pixels.</summary>
    public event Action<double, double>? Moved;

    public FloatingBadgeWindow()
    {
        Content = _view;
        MouseLeftButtonDown += (_, e) =>
        {
            _pressAt = PointToScreen(e.GetPosition(this));
            _pressLeft = Left;
            _pressTop = Top;
            _dragging = false;
            CaptureMouse();
            e.Handled = true;
        };
        MouseMove += (_, e) =>
        {
            if (_pressAt is not { } start) return;
            var now = PointToScreen(e.GetPosition(this));
            double dx = now.X - start.X, dy = now.Y - start.Y;
            if (!_dragging && (Math.Abs(dx) >= DragThresholdPx || Math.Abs(dy) >= DragThresholdPx))
            {
                _dragging = true;
                SuppressHover = true;
                RaiseHoverClosed();
            }
            if (_dragging)
            {
                double s = Scale;
                Left = _pressLeft + dx / s;
                Top = _pressTop + dy / s;
            }
        };
        MouseLeftButtonUp += (_, e) =>
        {
            ReleaseMouseCapture();
            bool dragged = _dragging;
            _pressAt = null;
            _dragging = false;
            SuppressHover = false;
            if (dragged)
            {
                var pill = PillTopLeftPhysical();
                Moved?.Invoke(pill.X, pill.Y);
            }
            else RaiseLeftClicked();
            e.Handled = true;
        };
    }

    public void Update(BadgeLook look, TrayIconModel icon, Theme theme, bool pulsing) => _view.Show(look, icon, theme, pulsing);

    /// <summary>Places the pill's top-left at a physical point.</summary>
    public void ShowAt(double pillX, double pillY)
    {
        double s = ScaleAt(pillX, pillY);
        MoveToPhysical(pillX - ViewMargin * s, pillY - ViewMargin * s);
        if (!IsVisible) Show();
        RaiseToTop();
    }

    /// <summary>Size of the pill itself in physical pixels (for default placement before it's first shown).</summary>
    public (double W, double H) PillSizePhysical()
    {
        _view.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double s = Scale;
        return ((_view.DesiredSize.Width - 2 * ViewMargin) * s, (_view.DesiredSize.Height - 2 * ViewMargin) * s);
    }

    private (double X, double Y) PillTopLeftPhysical()
    {
        double s = Scale;
        return ((Left + ViewMargin) * s, (Top + ViewMargin) * s);
    }
}

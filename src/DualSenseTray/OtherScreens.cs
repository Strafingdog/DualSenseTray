using System.Runtime.InteropServices;
using System.Windows.Threading;
using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Settings;
using DualSenseTray.Core.Status;
using DualSenseTray.Platform;
using DualSenseTray.Tray;
using DualSenseTray.Views;

namespace DualSenseTray;

/// <summary>
/// The battery on other screens: an icon on every second taskbar and the optional floating pill. Keeps them placed,
/// drawn, on top, and switched on or off per the settings.
/// </summary>
public sealed class OtherScreens : IDisposable
{
    private static readonly TimeSpan RelayoutEvery = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan PulseFor = TimeSpan.FromSeconds(4.1);

    private readonly Func<AppSettings> _settings;
    private readonly Action<double, double> _badgeMoved;
    private readonly Action<RectD, bool> _hover, _click;
    private readonly Action _unhover;
    private readonly Action<int, int> _menu;
    private readonly List<TaskbarIconWindow> _icons = new();
    private readonly DispatcherTimer _relayout, _pulseEnd;
    private FloatingBadgeWindow? _badge;

    private ControllerStatus _status = ControllerStatus.NotConnected;
    private Theme _theme;
    private int _iconSize = 16;
    private DateTimeOffset? _warnedAt;
    private bool _searching, _disposed;

    public OtherScreens(Func<AppSettings> settings, Action<double, double> badgeMoved, Action<RectD, bool> hover, Action unhover,
        Action<RectD, bool> click, Action<int, int> menu)
    {
        _settings = settings;
        _badgeMoved = badgeMoved;
        _hover = hover;
        _unhover = unhover;
        _click = click;
        _menu = menu;
        _relayout = new DispatcherTimer(RelayoutEvery, DispatcherPriority.Background, (_, _) => Relayout(), Dispatcher.CurrentDispatcher);
        _pulseEnd = new DispatcherTimer { Interval = PulseFor };
        _pulseEnd.Tick += (_, _) => { _pulseEnd.Stop(); Redraw(); };
    }

    public void Start()
    {
        Relayout();
        _relayout.Start();
    }

    /// <summary>New controller status, theme or icon size: redraw (and pop back above the taskbar).</summary>
    public void Refresh(ControllerStatus status, Theme theme, int iconSize)
    {
        _status = status;
        _theme = theme;
        _iconSize = iconSize;
        Redraw();
    }

    /// <summary>A low-battery warning fired: pulse the pill (Windows may be silencing notifications for a game).</summary>
    public void Warned()
    {
        _warnedAt = DateTimeOffset.Now;
        _pulseEnd.Stop();
        _pulseEnd.Start();
        Redraw();
    }

    /// <summary>
    /// Find the second taskbars again and place (or hide) each surface per the settings. The UI Automation search runs
    /// on a background thread (it's a cross-process query that can stall if Explorer is busy); results are applied here.
    /// </summary>
    public void Relayout()
    {
        var set = _settings();
        bool needBars = set.ShowOnSecondTaskbar || (set.ShowFloatingBadge && set.FloatingBadgeX is null);
        if (!needBars)
        {
            Apply(Array.Empty<SecondaryTaskbar>());
            return;
        }
        if (_searching) return;
        _searching = true;
        var ui = Dispatcher.CurrentDispatcher;
        Task.Run(SecondaryTaskbars.Find).ContinueWith(t => ui.BeginInvoke(() =>
        {
            _searching = false;
            if (!_disposed) Apply(t.IsCompletedSuccessfully ? t.Result : Array.Empty<SecondaryTaskbar>());
        }));
    }

    private void Apply(IReadOnlyList<SecondaryTaskbar> bars)
    {
        var set = _settings();
        IntPtr fullScreen = FullScreenMonitor();
        var slots = set.ShowOnSecondTaskbar
            ? bars.Select(b =>
            {
                IntPtr monitor = MonitorOf(b.Bounds);
                if (monitor == fullScreen) return (RectD?)null;   // a full-screen game or video: the taskbar is hidden, so are we
                double s = ScaleOf(monitor);
                return SecondTaskbarPlacement.Slot(b.Bounds, b.Clock, b.AppButtons, slotWidth: 32 * s, gap: 8 * s, monitor: MonitorRect(monitor));
            }).ToList()
            : new List<RectD?>();
        while (_icons.Count < slots.Count) _icons.Add(NewIcon());
        while (_icons.Count > slots.Count) { _icons[^1].Close(); _icons.RemoveAt(_icons.Count - 1); }
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] is { } slot) _icons[i].ShowAt(slot);
            else _icons[i].Hide();   // app buttons reached that spot, the bar is auto-hidden, or a full-screen window covers it
        }

        if (set.ShowFloatingBadge)
        {
            _badge ??= NewBadge();
            if (!_badge.IsDragging)   // never yank it back mid-drag
            {
                var (w, h) = _badge.PillSizePhysical();
                var (x, y) = set.FloatingBadgeX is { } sx && set.FloatingBadgeY is { } sy && BadgePlacement.IsVisible(sx, sy, w, h, WorkAreas())
                    ? (sx, sy)
                    : DefaultBadgeSpot(bars, w, h);
                if (MonitorOf(new RectD(x, y, w, h)) == fullScreen) _badge.Hide();
                else _badge.ShowAt(x, y);
            }
        }
        else _badge?.Hide();

        Redraw();
    }

    public void Dispose()
    {
        _disposed = true;
        _relayout.Stop();
        _pulseEnd.Stop();
        foreach (var i in _icons) i.Close();
        _icons.Clear();
        _badge?.Close();
    }

    private void Redraw()
    {
        HideOverFullScreen();
        var model = TrayIconModel.From(_status);
        // Each second screen may have its own scaling: draw the icon at that screen's own size, and only when it changed.
        foreach (var group in _icons.GroupBy(i => i.IsVisible ? i.IconSizePx : _iconSize))
        {
            string key = $"{model}|{_theme}|{group.Key}";
            byte[]? pixels = null;
            foreach (var i in group)
            {
                if (i.DrawnKey != key)
                {
                    i.SetIcon(pixels ??= IconRenderer.RenderBgra(model, _theme, group.Key), group.Key);
                    i.DrawnKey = key;
                }
                if (i.IsVisible) i.RaiseToTop();
            }
        }
        if (_badge is { IsVisible: true } badge)
        {
            var look = BadgeLook.From(_status);
            bool pulsing = BadgeLook.IsPulsing(_warnedAt, DateTimeOffset.Now);
            string key = $"{look}|{model}|{_theme}|{pulsing}";
            if (badge.DrawnKey != key)
            {
                badge.Update(look, model, _theme, pulsing);
                badge.DrawnKey = key;
            }
            badge.RaiseToTop();
        }
    }

    private TaskbarIconWindow NewIcon()
    {
        var w = new TaskbarIconWindow();
        Wire(w, fromBadge: false);
        return w;
    }

    private FloatingBadgeWindow NewBadge()
    {
        var w = new FloatingBadgeWindow();
        Wire(w, fromBadge: true);
        w.Moved += (x, y) => _badgeMoved(x, y);
        return w;
    }

    private void Wire(ScreenSurfaceWindow w, bool fromBadge)
    {
        w.HoverOpened += () => _hover(w.PhysicalBounds, fromBadge);
        w.HoverClosed += _unhover;
        w.LeftClicked += () => _click(w.PhysicalBounds, fromBadge);
        w.ContextMenuRequested += (x, y) => _menu(x, y);
    }

    /// <summary>Above the first second taskbar's right end; with no second screen, above the main taskbar's right end.</summary>
    private static (double X, double Y) DefaultBadgeSpot(IReadOnlyList<SecondaryTaskbar> bars, double w, double h)
    {
        if (bars.Count > 0) return BadgePlacement.Default(bars[0].Bounds, bars[0].Clock, w, h);
        var work = WorkAreas().FirstOrDefault();
        return BadgePlacement.Default(new RectD(work.Left, work.Bottom, work.Width, 0), null, w, h);
    }

    /// <summary>Step aside at once when a full-screen game or video takes over a screen (re-shown by the next relayout).</summary>
    private void HideOverFullScreen()
    {
        IntPtr fullScreen = FullScreenMonitor();
        if (fullScreen == IntPtr.Zero) return;
        foreach (var i in _icons)
            if (i.IsVisible && MonitorOf(i.PhysicalBounds) == fullScreen) i.Hide();
        if (_badge is { IsVisible: true } b && MonitorOf(b.PhysicalBounds) == fullScreen) b.Hide();
    }

    /// <summary>The screen a full-screen foreground window covers (not the desktop or a taskbar), or zero.</summary>
    private static IntPtr FullScreenMonitor()
    {
        IntPtr fg = GetForegroundWindow();
        if (fg == IntPtr.Zero || !GetWindowRect(fg, out var wr)) return IntPtr.Zero;
        var cls = new System.Text.StringBuilder(64);
        GetClassName(fg, cls, cls.Capacity);
        if (cls.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd") return IntPtr.Zero;
        IntPtr monitor = MonitorFromWindow(fg, 2);
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(monitor, ref info)) return IntPtr.Zero;
        var m = info.rcMonitor;
        bool covers = ScreenCover.IsFullScreen(new RectD(wr.Left, wr.Top, wr.Right - wr.Left, wr.Bottom - wr.Top),
            new RectD(m.Left, m.Top, m.Right - m.Left, m.Bottom - m.Top));
        return covers ? monitor : IntPtr.Zero;
    }

    private static IntPtr MonitorOf(RectD r)
    {
        var rc = new RECT { Left = (int)r.Left, Top = (int)r.Top, Right = (int)r.Right, Bottom = (int)r.Bottom };
        return MonitorFromRect(ref rc, 2);
    }

    private static RectD? MonitorRect(IntPtr monitor)
    {
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(monitor, ref info)) return null;
        var m = info.rcMonitor;
        return new RectD(m.Left, m.Top, m.Right - m.Left, m.Bottom - m.Top);
    }

    private static double ScaleOf(IntPtr monitor) =>
        GetDpiForMonitor(monitor, 0, out uint dpi, out _) == 0 && dpi > 0 ? dpi / 96.0 : 1.0;

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder name, int max);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromRect(ref RECT rect, uint flags);
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);

    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }
    private delegate bool MonitorEnum(IntPtr monitor, IntPtr hdc, IntPtr rect, IntPtr data);
    [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnum callback, IntPtr data);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

    /// <summary>Every screen's work area, primary first, in physical pixels.</summary>
    private static List<RectD> WorkAreas()
    {
        var areas = new List<(RectD Area, bool Primary)>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (m, _, _, _) =>
        {
            var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            if (GetMonitorInfo(m, ref info))
                areas.Add((new RectD(info.rcWork.Left, info.rcWork.Top, info.rcWork.Right - info.rcWork.Left, info.rcWork.Bottom - info.rcWork.Top), (info.dwFlags & 1) != 0));
            return true;
        }, IntPtr.Zero);
        return areas.OrderByDescending(a => a.Primary).Select(a => a.Area).ToList();
    }
}

using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using DualSenseTray.Core.Battery;
using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Session;
using DualSenseTray.Core.Settings;
using DualSenseTray.Core.Status;
using DualSenseTray.Platform;
using DualSenseTray.Tray;
using DualSenseTray.Views;
using static DualSenseTray.Interop.NativeShell;

namespace DualSenseTray;

/// <summary>Composition root: tray icon, hover card, panel, menu, settings and the controller monitor.</summary>
public partial class App : Application
{
    private Mutex? _singleInstance;
    private JsonStore<AppSettings> _settingsStore = null!;
    private JsonStore<LearnedRates> _ratesStore = null!;
    private JsonStore<int[]> _warningsStore = null!;
    private LowBatteryWarnings _warnings = null!;
    private BatteryEstimator _estimator = null!;
    private volatile AppSettings _settings = new();
    private Theme _theme;
    private ControllerStatus _status = ControllerStatus.NotConnected;

    private NotifyIconHost _host = null!;
    private HoverCardWindow? _hoverWindow;
    private PanelWindow? _panelWindow;
    private ControllerMonitor _monitor = null!;
    private IntPtr _icon;
    private readonly TrayIconState _trayState = new();
    private bool _iconShown;
    private OtherScreens? _otherScreens;
    private bool _hoverFromTray, _hoverFloating;
    private DateTimeOffset? _panelOpenedAt, _panelHiddenAt;
    private IDisposable? _exitListener;
    private readonly HoverGuard _hoverGuard = new();
    private System.Windows.Threading.DispatcherTimer? _hoverTimer;
    private RectD _hoverAnchor;
    private readonly string _exePath = Environment.ProcessPath ?? "";

    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT point);
    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            Start(e);
        }
        catch (Exception ex)
        {
            // Never leave an invisible copy holding the single-instance lock: log and quit, so the next launch works.
            AppLog.Write("start-up failed: " + ex);
            Shutdown();
        }
    }

    private void Start(StartupEventArgs e)
    {
        // Running as administrator would let any program in the session reach admin rights through this app's
        // user-writable files and folders. Restart as the normal user instead.
        if (Environment.IsPrivilegedProcess)
        {
            AppLog.Write("started as administrator: restarting without admin rights");
            try { System.Diagnostics.Process.Start("explorer.exe", $"\"{_exePath}\""); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { AppLog.Write("could not restart: " + ex.Message); }
            Shutdown();
            return;
        }

        // Two small pop-ups don't need the GPU; software rendering keeps the graphics driver out of an
        // always-running process (about 20 MB less once the pop-ups have been used).
        System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        DispatcherUnhandledException += (_, args) =>
        {
            AppLog.Write("UI error: " + args.Exception);
            args.Handled = true;   // an always-on tray app must not vanish over one bad click
        };
        if (e.Args.Contains("--exit", StringComparer.OrdinalIgnoreCase))
        {
            ExitSignal.Send();
            Shutdown();
            return;
        }
        _singleInstance = new Mutex(true, @"Local\DualSenseTray.SingleInstance", out bool first);
        if (!first)
        {
            Shutdown();
            return;
        }
        _exitListener = ExitSignal.Listen(ExitSignal.Name, () => Dispatcher.BeginInvoke(() => Shutdown()));

        _settingsStore = new JsonStore<AppSettings>(Path.Combine(AppLog.Folder, "settings.json"), new AppSettings());
        _ratesStore = new JsonStore<LearnedRates>(Path.Combine(AppLog.Folder, "learned.json"), LearnedRates.None);
        _warningsStore = new JsonStore<int[]>(Path.Combine(AppLog.Folder, "warnings.json"), []);
        _settings = _settingsStore.Load();
        _estimator = new BatteryEstimator(_ratesStore.Load());
        _warnings = new LowBatteryWarnings(_warningsStore.Load());
        ClaimStartupEntryIfFree();
        _theme = ThemeWatcher.Current();

        _host = new NotifyIconHost();

        _host.HoverOpened += () => ShowHover();
        _host.HoverClosed += HideHover;
        _host.LeftClicked += TogglePanel;
        _host.ContextMenuRequested += ShowMenu;
        _host.ThemeChanged += OnThemeChanged;
        _host.DpiOrTaskbarChanged += () => { _trayState.Invalidate(); RenderIcon(); _otherScreens?.Relayout(); };

        RenderIcon();
        AppLog.Write("started");

        // The estimator and warnings live on the monitor thread; their save callbacks run there too.
        var session = new ControllerSession(_estimator, _warnings, () => _settings);
        _monitor = new ControllerMonitor(session, action => Dispatcher.BeginInvoke(action), OnUpdate,
            () => _ratesStore.Save(_estimator.Rates), () => _warningsStore.Save(_warnings.Fired.ToArray()));
        _host.DeviceChanged += _monitor.Wake;

        // The battery on other screens (a full-screen game can cover the main taskbar).
        _otherScreens = new OtherScreens(() => _settings,
            badgeMoved: (x, y) => ApplySettings(_settings with { FloatingBadgeX = x, FloatingBadgeY = y }),
            hover: (anchor, floating) => ShowHover(anchor, floating), unhover: HideHover,
            click: (anchor, floating) => TogglePanel(anchor, floating), menu: ShowMenu);
        _otherScreens.Refresh(_status, _theme, NotifyIconHost.IconSizePx());
        _otherScreens.Start();
        _monitor.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _exitListener?.Dispose();
        _monitor?.Dispose();
        _otherScreens?.Dispose();
        _host?.Dispose();
        if (_icon != IntPtr.Zero) DestroyIcon(_icon);
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    /// <summary>Pop-ups are created on first use: most of the time only the tray icon exists.</summary>
    private HoverCardWindow Hover => _hoverWindow ??= new HoverCardWindow();

    private PanelWindow Panel
    {
        get
        {
            if (_panelWindow is not null) return _panelWindow;
            _panelWindow = new PanelWindow();
            _panelWindow.IsVisibleChanged += (_, _) =>
            {
                if (_panelWindow.IsVisible) _panelOpenedAt = DateTimeOffset.Now;
                else _panelHiddenAt = DateTimeOffset.Now;
            };
            _panelWindow.SettingsChanged += ApplySettings;
            _panelWindow.OpenPsAccessoriesRequested += OpenPsAccessories;
            return _panelWindow;
        }
    }

    private bool HoverVisible => _hoverWindow?.IsVisible == true;
    private bool PanelVisible => _panelWindow?.IsVisible == true;

    private void OnUpdate(SessionUpdate update)
    {
        _status = update.Status;
        RenderIcon();
        _otherScreens?.Refresh(_status, _theme, NotifyIconHost.IconSizePx());
        var icon = TrayIconModel.From(_status);
        if (HoverVisible) Hover.ShowAt(_hoverFromTray ? IconRect() : _hoverAnchor, StatusText.Hover(_status), icon, _theme, _hoverFloating);
        if (PanelVisible) Panel.Refresh(PanelModel.From(_status, PsAccessories.IsInstalled), _settings, icon);

        if (update.WarnAt is int threshold)
        {
            var (title, body) = WarningText.For(threshold, _status.TimeLeft);
            _host.Notify(title, body);
            _otherScreens?.Warned();
            AppLog.Write($"warned at {threshold}%");
        }
    }

    /// <summary>Talks to Explorer only when the icon or tooltip actually changed.</summary>
    private void RenderIcon()
    {
        var model = TrayIconModel.From(_status);
        int size = NotifyIconHost.IconSizePx();
        string tooltip = StatusText.Tooltip(_status);
        switch (_trayState.Next(model, _theme, size, tooltip))
        {
            case TrayChange.None:
                return;
            case TrayChange.Tooltip:
                _host.Update(_icon, tooltip);
                return;
        }

        IntPtr previous = _icon;
        _icon = IconRenderer.ToHIcon(IconRenderer.RenderBgra(model, _theme, size), size);
        if (!_iconShown) _host.Show(_icon, tooltip);
        else _host.Update(_icon, tooltip);
        _iconShown = true;
        if (previous != IntPtr.Zero) DestroyIcon(previous);
    }

    /// <param name="anchor">The second-taskbar icon or pill that was hovered; null for the main tray icon.</param>
    private void ShowHover(RectD? anchor = null, bool floating = false)
    {
        if (PanelVisible) return;
        _hoverFromTray = anchor is null;
        _hoverFloating = floating;
        _hoverAnchor = anchor ?? IconRect();
        Hover.ShowAt(_hoverAnchor, StatusText.Hover(_status), TrayIconModel.From(_status), _theme, floating);
        _hoverGuard.Reset();
        _hoverTimer ??= new System.Windows.Threading.DispatcherTimer(TimeSpan.FromMilliseconds(500),
            System.Windows.Threading.DispatcherPriority.Background, (_, _) => CheckHoverStillWanted(), Dispatcher);
        _hoverTimer.Start();
    }

    private void HideHover()
    {
        _hoverTimer?.Stop();
        _hoverWindow?.HideCard();
    }

    /// <summary>Backstop for a missed "pointer left the icon" message: the card is always-on-top, so never let it linger.</summary>
    private void CheckHoverStillWanted()
    {
        if (!HoverVisible) { _hoverTimer?.Stop(); return; }
        GetCursorPos(out var p);
        var icon = _hoverFromTray && _host.GetIconRect() is { Width: > 0 } r ? r : _hoverAnchor;
        if (_hoverGuard.ShouldHide(icon, p.X, p.Y, DateTimeOffset.Now)) HideHover();
    }

    private void TogglePanel() => TogglePanel(null);

    private void TogglePanel(RectD? anchor, bool floating = false)
    {
        HideHover();
        if (PanelVisible)
        {
            Panel.Hide();
            return;
        }
        if (PanelToggle.ShouldOpen(DateTimeOffset.Now, _panelOpenedAt, _panelHiddenAt)) OpenPanel(anchor, floating);
    }

    private void OpenPanel(RectD? anchor = null, bool floating = false) =>
        Panel.ShowAt(anchor ?? IconRect(), PanelModel.From(_status, PsAccessories.IsInstalled), _settings, TrayIconModel.From(_status), _theme, floating);

    private void ShowMenu(int x, int y)
    {
        HideHover();
        switch (TrayMenu.Show(_host.Hwnd, x, y, PsAccessories.IsInstalled, _settings.StartWithWindows, offerHideBadge: _settings.ShowFloatingBadge))
        {
            case TrayCommand.HideBadge: ApplySettings(_settings with { ShowFloatingBadge = false }); break;
            case TrayCommand.OpenPanel: OpenPanel(); break;
            case TrayCommand.OpenPsAccessories: OpenPsAccessories(); break;
            case TrayCommand.ToggleStartup: ApplySettings(_settings with { StartWithWindows = !_settings.StartWithWindows }); break;
            case TrayCommand.Exit: Shutdown(); break;
        }
    }

    private void OpenPsAccessories()
    {
        if (PsAccessories.TryOpen()) return;
        var (title, body) = WarningText.PsAccessoriesLaunchFailed();
        _host.Notify(title, body);
    }

    private void OnThemeChanged()
    {
        _theme = ThemeWatcher.Current();
        RenderIcon();
        _otherScreens?.Refresh(_status, _theme, NotifyIconHost.IconSizePx());
        var icon = TrayIconModel.From(_status);
        if (PanelVisible) Panel.ApplyTheme(PanelModel.From(_status, PsAccessories.IsInstalled), _settings, icon, _theme);
        if (HoverVisible) Hover.ShowAt(_hoverFromTray ? IconRect() : _hoverAnchor, StatusText.Hover(_status), icon, _theme, _hoverFloating);
    }

    private void ApplySettings(AppSettings settings)
    {
        var before = _settings;
        _settings = settings;
        if (!_settingsStore.TrySave(settings)) AppLog.Write("could not save settings");
        if (before.StartWithWindows != settings.StartWithWindows)
            SetStartupEntry(settings.StartWithWindows);   // an explicit choice: always applied (not on every pill drag)
        _otherScreens?.Relayout();
        if (PanelVisible) Panel.Refresh(PanelModel.From(_status, PsAccessories.IsInstalled), _settings, TrayIconModel.From(_status));
    }

    /// <summary>At startup: claim the startup entry only if it's free or already ours (never steal another copy's).</summary>
    private void ClaimStartupEntryIfFree()
    {
        try
        {
            string? current = RunKey.Current();
            bool ours = RunKey.ShouldTakeOverOnStartup(current, _exePath);
            if (_settings.StartWithWindows && ours) RunKey.Apply(true, _exePath);
            else if (!_settings.StartWithWindows && ours && current is not null) RunKey.Apply(false, _exePath);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            AppLog.Write("could not update startup entry: " + ex.Message);
        }
    }

    private void SetStartupEntry(bool enabled)
    {
        try { RunKey.Apply(enabled, _exePath); }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            AppLog.Write("could not update startup entry: " + ex.Message);
        }
    }

    /// <summary>The tray icon's rectangle, or a small box at the pointer if the shell can't say (icon in the overflow area).</summary>
    private RectD IconRect()
    {
        if (_host.GetIconRect() is { } r && r.Width > 0) return r;
        GetCursorPos(out var p);
        return new RectD(p.X - 8, p.Y - 8, 16, 16);
    }
}

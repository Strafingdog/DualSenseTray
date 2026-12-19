using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Settings;
using DualSenseTray.Core.Status;

namespace DualSenseTray.Views;

/// <summary>Borderless, transparent, topmost, no taskbar button.</summary>
public abstract class PopupWindow : Window
{
    protected PopupWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
    }

    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hwnd, int index, int value);
    private const int GWL_EXSTYLE = -20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;

    protected void AddExStyle(bool noActivate)
    {
        IntPtr hwnd = new WindowInteropHelper(this).EnsureHandle();
        int style = GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | (noActivate ? WS_EX_NOACTIVATE : 0);
        SetWindowLong(hwnd, GWL_EXSTYLE, style);
    }
}

/// <summary>The small card shown while the pointer rests on the tray icon. Never takes focus.</summary>
public sealed class HoverCardWindow : PopupWindow
{
    private readonly HoverCardView _view = new();

    public HoverCardWindow()
    {
        Content = _view;
        ShowActivated = false;
        Focusable = false;
        AddExStyle(noActivate: true);
    }

    /// <param name="floating">From the floating pill: placed next to it rather than at the taskbar edge.</param>
    public void ShowAt(RectD iconRect, HoverText text, TrayIconModel icon, Theme theme, bool floating = false)
    {
        _view.Show(text, icon, theme);
        PopupPositioner.Place(this, _view, iconRect, floating);
    }

    public void HideCard() => Hide();
}

/// <summary>The panel opened by clicking the tray icon. Closes on Esc or when it loses focus.</summary>
public sealed class PanelWindow : PopupWindow
{
    private readonly PanelView _view = new();

    public PanelWindow()
    {
        Content = _view;
        AddExStyle(noActivate: false);
        Deactivated += (_, _) => Hide();
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Hide(); };
        _view.SettingsChanged += s => SettingsChanged?.Invoke(s);
        _view.OpenPsAccessoriesRequested += () => { Hide(); OpenPsAccessoriesRequested?.Invoke(); };
    }

    public event Action<AppSettings>? SettingsChanged;
    public event Action? OpenPsAccessoriesRequested;

    public void ShowAt(RectD iconRect, PanelModel model, AppSettings settings, TrayIconModel icon, Theme theme, bool floating = false)
    {
        _view.Show(model, settings, icon, theme);
        PopupPositioner.Place(this, _view, iconRect, floating);
        Activate();
    }

    public void Refresh(PanelModel model, AppSettings settings, TrayIconModel icon)
    {
        if (IsVisible) _view.Refresh(model, settings, icon);
    }

    public void ApplyTheme(PanelModel model, AppSettings settings, TrayIconModel icon, Theme theme)
    {
        if (IsVisible) _view.Show(model, settings, icon, theme);
    }
}

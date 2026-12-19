using System.Runtime.InteropServices;
using System.Windows.Interop;
using DualSenseTray.Core.Platform;
using DualSenseTray.Interop;
using static DualSenseTray.Interop.NativeShell;

namespace DualSenseTray.Tray;

/// <summary>
/// Owns the tray icon (Shell_NotifyIcon, version 4) and a hidden window that receives its callbacks,
/// theme and taskbar broadcasts, and HID arrival/removal notices.
/// </summary>
public sealed class NotifyIconHost : IDisposable
{
    private const uint CallbackMessage = WM_APP + 1;
    private const uint IconId = 1;
    private const int WS_POPUP = unchecked((int)0x80000000), WS_EX_TOOLWINDOW = 0x80;

    private readonly HwndSource _source;
    private readonly uint _taskbarCreated;
    private IntPtr _deviceNotification;
    private IntPtr _icon;
    private string _tooltip = "";

    public event Action? HoverOpened, HoverClosed, LeftClicked, ThemeChanged, DpiOrTaskbarChanged, DeviceChanged;
    public event Action<int, int>? ContextMenuRequested;

    public NotifyIconHost()
    {
        // A hidden top-level tool window (not message-only), so broadcasts such as TaskbarCreated arrive.
        _source = new HwndSource(new HwndSourceParameters("DualSenseTray") { WindowStyle = WS_POPUP, ExtendedWindowStyle = WS_EX_TOOLWINDOW, Width = 0, Height = 0 });
        _source.AddHook(WndProc);
        _taskbarCreated = RegisterWindowMessage("TaskbarCreated");
        RegisterForHidNotifications();
    }

    public IntPtr Hwnd => _source.Handle;

    public void Show(IntPtr hIcon, string tooltip)
    {
        _icon = hIcon;
        _tooltip = tooltip;
        Add();
    }

    public void Update(IntPtr hIcon, string tooltip)
    {
        _icon = hIcon;
        _tooltip = tooltip;
        var data = Data(NIF_ICON | NIF_TIP);
        if (!Shell_NotifyIcon(NIM_MODIFY, ref data)) Add();
    }

    public void Notify(string title, string body)
    {
        var data = Data(NIF_INFO);
        data.szInfoTitle = Truncate(title, 63);
        data.szInfo = Truncate(body, 255);
        data.dwInfoFlags = NIIF_WARNING;
        Shell_NotifyIcon(NIM_MODIFY, ref data);
    }

    /// <summary>The icon's rectangle on screen in physical pixels, or null if the shell can't say (e.g. in the overflow area while closed).</summary>
    public RectD? GetIconRect()
    {
        var id = new NOTIFYICONIDENTIFIER { cbSize = Marshal.SizeOf<NOTIFYICONIDENTIFIER>(), hWnd = Hwnd, uID = IconId };
        if (Shell_NotifyIconGetRect(ref id, out var r) != 0) return null;
        return new RectD(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
    }

    /// <summary>The small-icon size for the taskbar's current DPI (16 at 100%).</summary>
    public static int IconSizePx()
    {
        IntPtr taskbar = FindWindow("Shell_TrayWnd", null);
        uint dpi = taskbar != IntPtr.Zero ? GetDpiForWindow(taskbar) : 96;
        return GetSystemMetricsForDpi(SM_CXSMICON, dpi == 0 ? 96 : dpi);
    }

    public void Dispose()
    {
        var data = Data(0);
        Shell_NotifyIcon(NIM_DELETE, ref data);
        if (_deviceNotification != IntPtr.Zero) UnregisterDeviceNotification(_deviceNotification);
        _source.RemoveHook(WndProc);
        _source.Dispose();
    }

    private void Add()
    {
        var data = Data(NIF_MESSAGE | NIF_ICON | NIF_TIP);   // no NIF_SHOWTIP: the shell sends NIN_POPUPOPEN/CLOSE instead
        Shell_NotifyIcon(NIM_ADD, ref data);
        data.uVersion = NOTIFYICON_VERSION_4;
        Shell_NotifyIcon(NIM_SETVERSION, ref data);
    }

    private NOTIFYICONDATAW Data(uint flags) => new()
    {
        cbSize = Marshal.SizeOf<NOTIFYICONDATAW>(),
        hWnd = Hwnd,
        uID = IconId,
        uFlags = flags,
        uCallbackMessage = CallbackMessage,
        hIcon = _icon,
        szTip = Truncate(_tooltip, 127),
        szInfo = "",
        szInfoTitle = "",
    };

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];

    private void RegisterForHidNotifications()
    {
        NativeHid.HidD_GetHidGuid(out var hidGuid);
        var filter = new DEV_BROADCAST_DEVICEINTERFACE
        {
            dbcc_size = Marshal.SizeOf<DEV_BROADCAST_DEVICEINTERFACE>(),
            dbcc_devicetype = DBT_DEVTYP_DEVICEINTERFACE,
            dbcc_classguid = hidGuid,
        };
        _deviceNotification = RegisterDeviceNotification(Hwnd, ref filter, 0);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == CallbackMessage)
        {
            int ev = (int)(lParam.ToInt64() & 0xFFFF);
            switch (ev)
            {
                case NIN_POPUPOPEN: HoverOpened?.Invoke(); break;
                case NIN_POPUPCLOSE: HoverClosed?.Invoke(); break;
                case NIN_SELECT or NIN_KEYSELECT: LeftClicked?.Invoke(); break;
                case WM_CONTEXTMENU:
                    long w = wParam.ToInt64();
                    ContextMenuRequested?.Invoke((short)(w & 0xFFFF), (short)((w >> 16) & 0xFFFF));
                    break;
            }
            handled = true;
        }
        else if (msg == _taskbarCreated)
        {
            Add();
            DpiOrTaskbarChanged?.Invoke();
        }
        else if (msg == WM_SETTINGCHANGE && lParam != IntPtr.Zero && Marshal.PtrToStringUni(lParam) == "ImmersiveColorSet")
        {
            ThemeChanged?.Invoke();
        }
        else if (msg is WM_DPICHANGED or WM_DISPLAYCHANGE)
        {
            DpiOrTaskbarChanged?.Invoke();
        }
        else if (msg == WM_DEVICECHANGE && wParam.ToInt64() is DBT_DEVICEARRIVAL or DBT_DEVICEREMOVECOMPLETE)
        {
            DeviceChanged?.Invoke();
        }
        return IntPtr.Zero;
    }
}

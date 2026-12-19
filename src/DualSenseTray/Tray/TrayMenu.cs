using static DualSenseTray.Interop.NativeShell;

namespace DualSenseTray.Tray;

public enum TrayCommand { None, OpenPanel, OpenPsAccessories, ToggleStartup, HideBadge, Exit }

/// <summary>The right-click menu (native Win32 menu, so it looks like Windows' own).</summary>
public static class TrayMenu
{
    public static TrayCommand Show(IntPtr owner, int x, int y, bool psAccessoriesInstalled, bool startWithWindows, bool offerHideBadge = false)
    {
        IntPtr menu = CreatePopupMenu();
        try
        {
            AppendMenu(menu, MF_STRING, (UIntPtr)TrayCommand.OpenPanel, "Open panel");
            if (psAccessoriesInstalled) AppendMenu(menu, MF_STRING, (UIntPtr)TrayCommand.OpenPsAccessories, "Open PlayStation Accessories");
            else AppendMenu(menu, MF_STRING | MF_GRAYED, (UIntPtr)TrayCommand.None, "PlayStation Accessories not found");
            AppendMenu(menu, MF_STRING | (startWithWindows ? MF_CHECKED : 0), (UIntPtr)TrayCommand.ToggleStartup, "Start with Windows");
            if (offerHideBadge) AppendMenu(menu, MF_STRING, (UIntPtr)TrayCommand.HideBadge, "Hide floating badge");
            AppendMenu(menu, MF_SEPARATOR, UIntPtr.Zero, null);
            AppendMenu(menu, MF_STRING, (UIntPtr)TrayCommand.Exit, "Exit");

            SetForegroundWindow(owner);   // so the menu closes when you click elsewhere
            int command = TrackPopupMenuEx(menu, TPM_RETURNCMD | TPM_RIGHTBUTTON | TPM_BOTTOMALIGN, x, y, owner, IntPtr.Zero);
            PostMessage(owner, 0, IntPtr.Zero, IntPtr.Zero);   // WM_NULL, per the TrackPopupMenu docs
            return (TrayCommand)command;
        }
        finally
        {
            DestroyMenu(menu);
        }
    }
}

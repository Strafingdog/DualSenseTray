using System.Runtime.InteropServices;
using DualSenseTray.Core.Platform;
using DualSenseTray.Platform;
using DualSenseTray.Views;

namespace DualSenseTray.Tests.Views;

/// <summary>Needs the second screen with its taskbar (as on the author's PC).</summary>
[Trait("Category", "Hardware")]
[Collection("SecondScreen")]   // one UI Automation search at a time, as in the app
public class ScreenWindowsTests
{
    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out RECT r);

    [Fact]
    public void TaskbarIcon_FillsItsWholeSlot_OnTheSecondScreen()
    {
        var bar = SecondaryTaskbars.Find().First();
        var slot = SecondTaskbarPlacement.Slot(bar.Bounds, bar.Clock, bar.AppButtons)!.Value;

        var actual = Sta.Run(() =>
        {
            var w = new TaskbarIconWindow();
            w.ShowAt(slot);
            GetWindowRect(new System.Windows.Interop.WindowInteropHelper(w).Handle, out var r);
            w.Close();
            return new RectD(r.L, r.T, r.R - r.L, r.B - r.T);
        });

        Assert.Equal(slot, actual);
    }
}

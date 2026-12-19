using System.Runtime.InteropServices;
using DualSenseTray.Core.Protocol;
using DualSenseTray.Hid;
using Microsoft.Win32.SafeHandles;

namespace DualSenseTray.Tests.Hid;

/// <summary>Our handle must never stop another program opening the controller (anti-goal: no effect on games or Steam).</summary>
public class SharingTests
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sa, uint creation, uint flags, IntPtr template);

    private const uint GENERIC_READ = 0x80000000, GENERIC_WRITE = 0x40000000, FILE_SHARE_READ = 1, OPEN_EXISTING = 3;

    [Fact]
    public void Open_NeverAsksForWriteAccess() =>
        Assert.Equal(0u, HidDevice.DesiredAccess & GENERIC_WRITE);

    [Fact]
    [Trait("Category", "Hardware")]
    public void Usb_OurHandle_DoesNotBlockAReaderThatDeniesWriters()
    {
        var usb = HidEnumerator.FindDualSenses().FirstOrDefault(d => d.Transport == Transport.Usb);
        Assert.NotNull(usb);

        // Control: if some other program already holds write access, a deny-writers open fails regardless of us.
        using (var control = CreateFile(usb.Path, GENERIC_READ, FILE_SHARE_READ, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero))
            if (control.IsInvalid) return;   // inconclusive here; Open_NeverAsksForWriteAccess still covers it

        using var ours = HidDevice.Open(usb);
        using var theirs = CreateFile(usb.Path, GENERIC_READ, FILE_SHARE_READ, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
        Assert.False(theirs.IsInvalid, $"open failed, win32 error {Marshal.GetLastWin32Error()}");
        Assert.NotNull(ours.GetFeature(0x20));   // feature reads still work on a read-only handle
    }
}

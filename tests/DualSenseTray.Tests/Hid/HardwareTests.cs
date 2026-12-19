using DualSenseTray.Core.Protocol;
using DualSenseTray.Hid;

namespace DualSenseTray.Tests.Hid;

/// <summary>Needs the real controller. Excluded from the normal run: dotnet test --filter Category=Hardware.</summary>
[Trait("Category", "Hardware")]
public class HardwareTests
{
    [Fact]
    public void Usb_FindOpenRead_AndFirmware()
    {
        var usb = HidEnumerator.FindDualSenses().FirstOrDefault(d => d.Transport == Transport.Usb);
        Assert.NotNull(usb);   // the controller must be plugged in by USB

        using var dev = HidDevice.Open(usb);
        var report = dev.ReadLatest(TimeSpan.FromSeconds(1));
        Assert.NotNull(report);

        var reading = DualSenseReport.Parse(report, Transport.Usb);
        Assert.NotNull(reading);
        Assert.InRange(reading.Level!.Value, 0, 10);

        var feature = dev.GetFeature(0x20);
        Assert.NotNull(feature);
        Assert.True(FirmwareInfo.Parse(feature)!.Built.Year >= 2020);
    }

    [Fact]
    public void Bluetooth_WhenPresent_ReadsFullReport()
    {
        var bt = HidEnumerator.FindDualSenses().FirstOrDefault(d => d.Transport == Transport.Bluetooth);
        if (bt is null) return;   // no Bluetooth controller connected right now

        Assert.NotNull(bt.ParentInstanceId);
        Assert.StartsWith(@"BTHENUM\", bt.ParentInstanceId, StringComparison.OrdinalIgnoreCase);

        using var dev = HidDevice.Open(bt);
        dev.GetFeature(0x05);   // switch to full reports
        byte[]? report = null;
        for (int i = 0; i < 5 && report?[0] != 0x31; i++) report = dev.ReadLatest(TimeSpan.FromSeconds(1));

        Assert.NotNull(report);
        Assert.Equal(0x31, report[0]);
        Assert.InRange(DualSenseReport.Parse(report, Transport.Bluetooth)!.Level!.Value, 0, 10);
    }
}

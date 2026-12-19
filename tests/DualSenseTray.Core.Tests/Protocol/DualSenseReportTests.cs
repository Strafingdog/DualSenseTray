using DualSenseTray.Core.Protocol;

namespace DualSenseTray.Core.Tests.Protocol;

public class DualSenseReportTests
{
    [Fact]
    public void Usb_Fixture_IsLevel6Charging()
    {
        var r = DualSenseReport.Parse(Fixtures.UsbReport, Transport.Usb)!;
        Assert.Equal(ReportMode.Full, r.Mode);
        Assert.Equal(6, r.Level);
        Assert.Equal(ChargeState.Charging, r.Charge);
        Assert.Equal(0x08, r.JackFlags);
    }

    [Theory]
    [InlineData(0x05, 5, ChargeState.Discharging)]
    [InlineData(0x15, 5, ChargeState.Charging)]
    [InlineData(0x27, 10, ChargeState.Full)]   // Full always reports level 10
    [InlineData(0xA3, 3, ChargeState.Fault)]
    [InlineData(0xB3, 3, ChargeState.Fault)]
    [InlineData(0xF3, 3, ChargeState.Fault)]
    [InlineData(0x0C, 10, ChargeState.Discharging)] // nibble above 10 clamps to 10
    public void Usb_StatusByte53_Decodes(byte status, int level, ChargeState charge)
    {
        var report = Fixtures.UsbReport;
        report[53] = status;

        var r = DualSenseReport.Parse(report, Transport.Usb)!;

        Assert.Equal(level, r.Level);
        Assert.Equal(charge, r.Charge);
    }

    [Fact]
    public void Bluetooth_Full_ReadsByte54()
    {
        var r = DualSenseReport.Parse(Fixtures.BluetoothFullFrom(Fixtures.UsbReport), Transport.Bluetooth)!;
        Assert.Equal(ReportMode.Full, r.Mode);
        Assert.Equal(6, r.Level);
        Assert.Equal(ChargeState.Charging, r.Charge);
        Assert.Equal(0x08, r.JackFlags);
    }

    [Fact]
    public void Bluetooth_RealFull_IsLevel7Discharging()
    {
        var r = DualSenseReport.Parse(Fixtures.BtFullReport, Transport.Bluetooth)!;
        Assert.Equal(ReportMode.Full, r.Mode);
        Assert.Equal(7, r.Level);
        Assert.Equal(ChargeState.Discharging, r.Charge);
        Assert.Equal(0x00, r.JackFlags);
    }

    [Fact]
    public void Bluetooth_Simple_HasNoBattery()
    {
        var report = new byte[78];
        report[0] = 0x01;

        var r = DualSenseReport.Parse(report, Transport.Bluetooth)!;

        Assert.Equal(ReportMode.Simple, r.Mode);
        Assert.Null(r.Level);
        Assert.Null(r.Charge);
    }

    [Fact]
    public void Bluetooth_RealSimple_HasNoBattery()
    {
        var r = DualSenseReport.Parse(Fixtures.BtSimpleReport, Transport.Bluetooth)!;
        Assert.Equal(ReportMode.Simple, r.Mode);
        Assert.Null(r.Level);
        Assert.Null(r.Charge);
    }

    [Fact]
    public void Unknown_Or_Short_ReturnsNull()
    {
        Assert.Null(DualSenseReport.Parse(ReadOnlySpan<byte>.Empty, Transport.Usb));
        Assert.Null(DualSenseReport.Parse(ReadOnlySpan<byte>.Empty, Transport.Bluetooth));

        var wrongId = Fixtures.UsbReport;
        wrongId[0] = 0x05;
        Assert.Null(DualSenseReport.Parse(wrongId, Transport.Usb));

        Assert.Null(DualSenseReport.Parse(Fixtures.UsbReport.AsSpan(0, 10), Transport.Usb));
        Assert.Null(DualSenseReport.Parse(Fixtures.BtFullReport.AsSpan(0, 40), Transport.Bluetooth));
    }
}

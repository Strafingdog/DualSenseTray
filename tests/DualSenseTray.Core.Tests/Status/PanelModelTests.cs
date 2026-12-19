using DualSenseTray.Core.Protocol;
using DualSenseTray.Core.Status;
using static DualSenseTray.Core.Tests.Status.S;

namespace DualSenseTray.Core.Tests.Status;

public class PanelModelTests
{
    private static readonly FirmwareInfo Fw = FirmwareInfo.Parse(Fixtures.Feature20)!;

    [Fact]
    public void Connected_AllKnown_RowsInOrder()
    {
        var s = Make(percent: 65, level: 6, headset: HeadsetState.Nothing, firmware: Fw, address: "12:34:56:78:9A:BC", left: M(300));

        var m = PanelModel.From(s, psAccessoriesInstalled: true);

        Assert.Equal("65%", m.Percent);
        Assert.Equal("On battery \u00B7 about 5 h left", m.StatusLine);
        Assert.True(m.Connected);
        Assert.True(m.ShowPsAccessoriesButton);
        Assert.Equal(new[]
        {
            new PanelRow("Controller reading", "60-69%"),
            new PanelRow("Connection", "USB cable"),
            new PanelRow("Headset jack", "Nothing plugged in"),
            new PanelRow("Firmware", "06.41 \u00B7 built 17 Mar 2026"),
            new PanelRow("Controller address", "12:34:56:78:9A:BC", Monospace: true),
        }, m.Rows);
    }

    [Fact]
    public void HeadphonesPlugged_Row()
    {
        var m = PanelModel.From(Make(headset: HeadsetState.Plugged), false);
        Assert.Contains(new PanelRow("Headset jack", "Headphones plugged in"), m.Rows);
    }

    [Fact]
    public void HeadsetWithMic_Row()
    {
        var m = PanelModel.From(Make(headset: HeadsetState.PluggedWithMic), false);
        Assert.Contains(new PanelRow("Headset jack", "Headset with mic plugged in"), m.Rows);
    }

    [Fact]
    public void UnknownHeadset_AndAddressAndFirmware_RowsOmitted()
    {
        var m = PanelModel.From(Make(level: 7), false);
        Assert.Equal(new[] { "Controller reading", "Connection" }, m.Rows.Select(r => r.Label));
    }

    [Fact]
    public void BatteryUnknown_NoReadingRow_NoPercent()
    {
        var m = PanelModel.From(BluetoothUnknown with { Address = "12:34:56:78:9A:BC" }, false);
        Assert.Null(m.Percent);
        Assert.Equal(new[] { "Connection", "Controller address" }, m.Rows.Select(r => r.Label));
    }

    [Fact]
    public void NotConnected_Empty()
    {
        var m = PanelModel.From(ControllerStatus.NotConnected, true);
        Assert.False(m.Connected);
        Assert.Null(m.Percent);
        Assert.Empty(m.Rows);
        Assert.Equal("Not connected", m.StatusLine);
    }

    [Fact]
    public void PsAccessoriesMissing_ShowsAPlainWarning()
    {
        var m = PanelModel.From(Full, psAccessoriesInstalled: false);
        Assert.Equal("PlayStation Accessories not found", m.PsAccessoriesWarning?.Title);
        Assert.Equal("Firmware updates need Sony's PlayStation Accessories app, which isn't installed on this PC. " +
                     "Install it from Sony's website, then open this panel again.", m.PsAccessoriesWarning?.Body);
    }

    [Fact]
    public void PsAccessoriesInstalled_NoWarning() =>
        Assert.Null(PanelModel.From(Full, psAccessoriesInstalled: true).PsAccessoriesWarning);

    [Fact]
    public void PsAccessoriesMissing_HidesButton() =>
        Assert.False(PanelModel.From(Full, psAccessoriesInstalled: false).ShowPsAccessoriesButton);
}

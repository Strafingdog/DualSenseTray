using DualSenseTray.Core.Status;
using static DualSenseTray.Core.Tests.Status.S;

namespace DualSenseTray.Core.Tests.Status;

public class StatusTextTests
{
    // --- Hover card -------------------------------------------------------

    [Fact]
    public void Hover_NotConnected() => Assert.Equal(
        new HoverText("DualSense", null, null, "Not connected", "Connect it with a USB cable or Bluetooth"),
        StatusText.Hover(ControllerStatus.NotConnected));

    [Fact]
    public void Hover_BluetoothUnknown() => Assert.Equal(
        new HoverText("DualSense", null, null, "Connected over Bluetooth",
            "The battery shows once Steam or a game is running, or turn on Read battery over Bluetooth."),
        StatusText.Hover(BluetoothUnknown));

    [Fact]
    public void Hover_BluetoothUnknown_SettingOn_SaysReading() =>
        Assert.Equal("Reading the battery\u2026", StatusText.Hover(BluetoothUnknown with { BluetoothReadOn = true }).Line2);

    [Fact]
    public void Hover_UsbBatteryNotYetKnown_SaysReading() => Assert.Equal(
        new HoverText("DualSense", null, null, "Connected by USB cable", "Reading the battery\u2026"),
        StatusText.Hover(Make(ConnectionKind.Usb, known: false, percent: 0, level: 0)));

    [Fact]
    public void Panel_UsbBatteryNotYetKnown() =>
        Assert.Equal("Reading the battery\u2026", StatusText.PanelStatusLine(Make(ConnectionKind.Usb, known: false, percent: 0, level: 0)));

    [Fact]
    public void Tooltip_UsbBatteryNotYetKnown() =>
        Assert.Equal("DualSense: reading the battery", StatusText.Tooltip(Make(ConnectionKind.Usb, known: false, percent: 0, level: 0)));

    [Fact]
    public void Hover_Charging_WithEstimate() => Assert.Equal(
        new HoverText("DualSense", "40%", "Charging", "USB cable", "Full in about 1 h 30 min"),
        StatusText.Hover(Charging40(M(90))));

    [Fact]
    public void Hover_Charging_NoEstimate() =>
        Assert.Equal("Estimating time to full\u2026", StatusText.Hover(Charging40(null)).Line2);

    [Fact]
    public void Hover_Charging_ZeroLeft_IsAlmostFull() =>
        Assert.Equal("Almost full", StatusText.Hover(Charging40(TimeSpan.Zero)).Line2);

    [Fact]
    public void Hover_Full() => Assert.Equal(
        new HoverText("DualSense", "100%", "Full", "USB cable", null),
        StatusText.Hover(Full));

    [Fact]
    public void Hover_OnBattery_WithEstimate() => Assert.Equal(
        new HoverText("DualSense", "70%", null, "On battery \u00B7 Bluetooth", "About 5 h left"),
        StatusText.Hover(OnBattery70(M(300))));

    [Fact]
    public void Hover_OnBattery_NoEstimate() =>
        Assert.Equal("Estimating time left\u2026", StatusText.Hover(OnBattery70(null)).Line2);

    [Fact]
    public void Hover_Fault() => Assert.Equal(
        new HoverText("DualSense", "70%", null, "Not charging \u00B7 USB cable", "The controller reports a charging fault"),
        StatusText.Hover(Fault70));

    // --- Panel status line ------------------------------------------------

    [Fact] public void Panel_NotConnected() => Assert.Equal("Not connected", StatusText.PanelStatusLine(ControllerStatus.NotConnected));
    [Fact] public void Panel_BluetoothUnknown() => Assert.Equal("Battery unknown over Bluetooth", StatusText.PanelStatusLine(BluetoothUnknown));
    [Fact] public void Panel_Charging() => Assert.Equal("Charging \u00B7 full in about 1 h 30 min", StatusText.PanelStatusLine(Charging40(M(90))));
    [Fact] public void Panel_Charging_NoEstimate() => Assert.Equal("Charging \u00B7 estimating time to full\u2026", StatusText.PanelStatusLine(Charging40(null)));
    [Fact] public void Panel_Charging_AlmostFull() => Assert.Equal("Charging \u00B7 almost full", StatusText.PanelStatusLine(Charging40(TimeSpan.Zero)));
    [Fact] public void Panel_Full() => Assert.Equal("Fully charged", StatusText.PanelStatusLine(Full));
    [Fact] public void Panel_OnBattery() => Assert.Equal("On battery \u00B7 about 5 h left", StatusText.PanelStatusLine(OnBattery70(M(300))));
    [Fact] public void Panel_OnBattery_NoEstimate() => Assert.Equal("On battery \u00B7 estimating time left\u2026", StatusText.PanelStatusLine(OnBattery70(null)));
    [Fact] public void Panel_Fault() => Assert.Equal("Not charging \u00B7 charging fault", StatusText.PanelStatusLine(Fault70));

    // --- Tooltip ----------------------------------------------------------

    [Fact] public void Tooltip_NotConnected() => Assert.Equal("DualSense: not connected", StatusText.Tooltip(ControllerStatus.NotConnected));
    [Fact] public void Tooltip_BluetoothUnknown() => Assert.Equal("DualSense: battery unknown", StatusText.Tooltip(BluetoothUnknown));
    [Fact] public void Tooltip_Charging() => Assert.Equal("DualSense: 40%, charging", StatusText.Tooltip(Charging40(null)));
    [Fact] public void Tooltip_Full() => Assert.Equal("DualSense: fully charged", StatusText.Tooltip(Full));
    [Fact] public void Tooltip_OnBattery() => Assert.Equal("DualSense: 70%, on battery", StatusText.Tooltip(OnBattery70(null)));
    [Fact] public void Tooltip_Fault() => Assert.Equal("DualSense: 70%, not charging", StatusText.Tooltip(Fault70));

    // --- Small helpers ----------------------------------------------------

    [Theory]
    [InlineData(3, "5 min")]
    [InlineData(47, "45 min")]
    [InlineData(59, "1 h")]
    [InlineData(90, "1 h 30 min")]
    [InlineData(300, "5 h")]
    [InlineData(304, "5 h")]
    [InlineData(306, "5 h 10 min")]
    public void Duration_Rounds(double minutes, string expected) => Assert.Equal(expected, StatusText.Duration(M(minutes)));

    [Fact] public void ReadingBand_Level6() => Assert.Equal("60-69%", StatusText.ReadingBand(6));
    [Fact] public void ReadingBand_Level10() => Assert.Equal("100%", StatusText.ReadingBand(10));

    [Fact] public void ConnectionName_Usb() => Assert.Equal("USB cable", StatusText.ConnectionName(ConnectionKind.Usb));
    [Fact] public void ConnectionName_Bluetooth() => Assert.Equal("Bluetooth", StatusText.ConnectionName(ConnectionKind.Bluetooth));
}

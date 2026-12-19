using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Status;
using static DualSenseTray.Core.Tests.Status.S;

namespace DualSenseTray.Core.Tests.Status;

public class TrayIconModelTests
{
    [Fact]
    public void NotConnected_IsDisconnected_Empty() =>
        Assert.Equal(new TrayIconModel(IconKind.Disconnected, 0, Severity.Normal), TrayIconModel.From(ControllerStatus.NotConnected));

    [Fact]
    public void BluetoothUnknown_IsUnknown() =>
        Assert.Equal(IconKind.Unknown, TrayIconModel.From(BluetoothUnknown).Kind);

    [Fact]
    public void Charging_IsCharging() =>
        Assert.Equal(IconKind.Charging, TrayIconModel.From(Charging40(null)).Kind);

    [Fact]
    public void Full_IsFullLevel_Normal() =>
        Assert.Equal(new TrayIconModel(IconKind.Level, 1.0, Severity.Normal), TrayIconModel.From(Full));

    [Fact]
    public void OnBattery_IsLevel_FillFromPercent() =>
        Assert.Equal(new TrayIconModel(IconKind.Level, 0.7, Severity.Normal), TrayIconModel.From(OnBattery70(null)));

    [Fact]
    public void Fault_IsLevel() =>
        Assert.Equal(IconKind.Level, TrayIconModel.From(Fault70).Kind);

    [Fact]
    public void Under_FillsHalfThePercent() =>
        Assert.Equal(0.05, TrayIconModel.From(Make(percent: 10, under: true, level: 0)).Fill, 6);

    [Theory]
    [InlineData(25, false, Severity.Normal)]
    [InlineData(20, false, Severity.Low)]
    [InlineData(15, false, Severity.Low)]
    [InlineData(10, false, Severity.Critical)]
    [InlineData(10, true, Severity.Critical)]
    public void Severity_FromShownPercent(int percent, bool under, Severity expected) =>
        Assert.Equal(expected, TrayIconModel.From(Make(percent: percent, under: under, level: percent / 10)).Severity);

    [Fact]
    public void Palette_Dark()
    {
        var p = IconPalette.For(Theme.Dark);
        Assert.Equal(new IconPalette("#FFFFFF", "#3D9BFF", "#FFB020", "#FF5A5F", 0.4), p);
    }

    [Fact]
    public void Palette_Light()
    {
        var p = IconPalette.For(Theme.Light);
        Assert.Equal(new IconPalette("#1A1A1A", "#0062C4", "#C77800", "#D42A2A", 0.4), p);
    }
}

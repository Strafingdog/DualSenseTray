using DualSenseTray.Core.Battery;
using DualSenseTray.Core.Protocol;

namespace DualSenseTray.Core.Tests.Battery;

public class LowBatteryWarningsTests
{
    private static BatteryDisplay P(int p) => new(p, false);
    private static BatteryDisplay Under(int p) => new(p, true);
    private const ChargeState D = ChargeState.Discharging;

    [Fact]
    public void DischargingSequence_FiresEachThresholdOnce()
    {
        var w = new LowBatteryWarnings();
        var shown = new[] { P(25), P(20), P(20), P(15), P(10), Under(10), P(5), Under(5) };
        int?[] expected = { null, 20, null, null, 10, null, 5, null };

        Assert.Equal(expected, shown.Select(d => w.Check(d, D)).ToArray());
    }

    [Fact]
    public void FirstReadingAt10_Fires10_AndNever20()
    {
        var w = new LowBatteryWarnings();
        Assert.Equal(10, w.Check(P(10), D));
        Assert.Null(w.Check(P(20), D));
    }

    [Fact]
    public void FirstReadingUnder5_Fires5()
    {
        Assert.Equal(5, new LowBatteryWarnings().Check(Under(5), D));
    }

    [Fact]
    public void FirstReadingUnder10_Fires10()
    {
        Assert.Equal(10, new LowBatteryWarnings().Check(Under(10), D));
    }

    [Theory]
    [InlineData(ChargeState.Charging)]
    [InlineData(ChargeState.Full)]
    public void ChargingOrFull_Resets(ChargeState resetState)
    {
        var w = new LowBatteryWarnings();
        Assert.Equal(20, w.Check(P(20), D));
        Assert.Null(w.Check(P(20), resetState));
        Assert.Equal(20, w.Check(P(20), D));
    }

    [Fact]
    public void Restored_DoesNotRefire_AfterARestart()
    {
        var w = new LowBatteryWarnings(new[] { 20 });
        Assert.Null(w.Check(P(20), D));
        Assert.Equal(10, w.Check(P(10), D));
    }

    [Fact]
    public void Fired_ReflectsWhatWasAnnounced_AndChargingClearsIt()
    {
        var w = new LowBatteryWarnings();
        w.Check(P(10), D);
        Assert.Equal(new[] { 10, 20 }, w.Fired.OrderBy(t => t));
        w.Check(P(10), ChargeState.Charging);
        Assert.Empty(w.Fired);
    }

    [Fact]
    public void Thresholds_Are20_10_5()
    {
        Assert.Equal(new[] { 20, 10, 5 }, LowBatteryWarnings.Thresholds);
    }
}

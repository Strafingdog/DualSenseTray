using DualSenseTray.Core.Battery;
using DualSenseTray.Core.Protocol;

namespace DualSenseTray.Core.Tests.Battery;

public class BatteryEstimatorTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    private const ChargeState D = ChargeState.Discharging, C = ChargeState.Charging;
    private static TimeSpan M(double minutes) => TimeSpan.FromMinutes(minutes);
    private static BatteryEstimator With(double? discharge = null, double? charge = null) =>
        new(new LearnedRates(discharge is null ? null : M(discharge.Value), charge is null ? null : M(charge.Value)));

    /// <summary>Observes the same reading once a minute from <paramref name="from"/> to <paramref name="to"/> inclusive, like the app's tick.</summary>
    private static void Feed(BatteryEstimator e, int level, ChargeState charge, TimeSpan from, TimeSpan to)
    {
        for (var t = from; t <= to; t += M(1)) e.Observe(level, charge, T0 + t);
    }

    [Fact]
    public void UnknownPosition_ShowsLowerFigure()
    {
        var e = With(40);
        e.Observe(6, D, T0);
        Assert.Equal(new BatteryDisplay(60, false), e.Display(T0));
    }

    [Fact]
    public void Level0_Unknown_ShowsUnder10()
    {
        var e = With(40);
        e.Observe(0, D, T0);
        Assert.Equal("Under 10%", e.Display(T0).Text);
    }

    [Fact]
    public void Full_And_Level10_Show100()
    {
        var full = With();
        full.Observe(9, ChargeState.Full, T0);
        Assert.Equal("100%", full.Display(T0).Text);

        var ten = With();
        ten.Observe(10, D, T0);
        Assert.Equal("100%", ten.Display(T0).Text);
    }

    [Fact]
    public void LearnsDischargeStep()
    {
        var e = With();
        e.Observe(7, D, T0);
        Assert.False(e.Observe(6, D, T0 + M(1)));
        Feed(e, 6, D, M(2), M(40));
        Assert.True(e.Observe(5, D, T0 + M(41)));
        Assert.Equal(M(40), e.Rates.DischargeStep);
    }

    [Fact]
    public void Ema_BlendsNewStep()
    {
        var e = With(40);
        e.Observe(7, D, T0);
        e.Observe(6, D, T0 + M(1));
        Feed(e, 6, D, M(2), M(60));
        e.Observe(5, D, T0 + M(61));
        Assert.Equal(M(46), e.Rates.DischargeStep);
    }

    [Fact]
    public void IgnoresOutlierStep()
    {
        var e = With();
        e.Observe(7, D, T0);
        e.Observe(6, D, T0 + M(1));
        Assert.False(e.Observe(5, D, T0 + M(1.5)));
        Assert.Null(e.Rates.DischargeStep);
    }

    private static BatteryEstimator EnteredLevel5At10Minutes()
    {
        var e = With(40);
        Feed(e, 6, D, M(0), M(9));
        e.Observe(5, D, T0 + M(10));
        return e;
    }

    [Fact]
    public void ShowsUpperThenLowerHalf()
    {
        var e = EnteredLevel5At10Minutes();
        Assert.Equal("55%", e.Display(T0 + M(29)).Text);
        Assert.Equal("50%", e.Display(T0 + M(31)).Text);
    }

    [Fact]
    public void Level0_KnownHalves()
    {
        var e = With(40);
        e.Observe(1, D, T0);
        e.Observe(0, D, T0 + M(1));
        Assert.Equal("5%", e.Display(T0 + M(11)).Text);
        Assert.Equal("Under 5%", e.Display(T0 + M(31)).Text);
    }

    [Fact]
    public void Gap_ResetsPosition()
    {
        var e = With(40);
        e.Observe(6, D, T0);
        e.Observe(5, D, T0 + M(1));
        e.Observe(5, D, T0 + M(4));   // 3 minutes without a reading
        Assert.Equal("50%", e.Display(T0 + M(4)).Text);
    }

    [Fact]
    public void DirectionChange_ResetsPosition()
    {
        var e = With(40, 20);
        e.Observe(6, D, T0);
        e.Observe(5, D, T0 + M(1));
        Feed(e, 5, C, M(2), M(12));
        Assert.Equal("50%", e.Display(T0 + M(12)).Text);
    }

    [Fact]
    public void ChargingHalves()
    {
        var e = With(charge: 20);
        e.Observe(4, C, T0);
        e.Observe(5, C, T0 + M(1));
        Assert.Equal("50%", e.Display(T0 + M(6)).Text);
        Assert.Equal("55%", e.Display(T0 + M(12)).Text);
    }

    [Fact]
    public void TimeLeft_KnownPosition()
    {
        var e = With(40);
        e.Observe(6, D, T0);
        e.Observe(5, D, T0 + M(1));
        Assert.Equal(M(230), e.TimeLeft(T0 + M(11)));
    }

    [Fact]
    public void TimeLeft_UnknownPosition_AssumesMidStep()
    {
        var e = With(40);
        e.Observe(5, D, T0);
        Assert.Equal(M(220), e.TimeLeft(T0));
    }

    [Fact]
    public void TimeLeft_NoRate_IsNull()
    {
        var e = With();
        e.Observe(5, D, T0);
        Assert.Null(e.TimeLeft(T0));
    }

    [Fact]
    public void TimeLeft_WhileCharging_IsNull()
    {
        var e = With(40, 20);
        e.Observe(5, C, T0);
        Assert.Null(e.TimeLeft(T0));
    }

    [Fact]
    public void TimeToFull()
    {
        var e = With(charge: 20);
        e.Observe(4, C, T0);
        e.Observe(5, C, T0 + M(1));
        Assert.Equal(M(95), e.TimeToFull(T0 + M(6)));

        var ten = With(charge: 20);
        ten.Observe(10, C, T0);
        Assert.Equal(TimeSpan.Zero, ten.TimeToFull(T0));
    }

    [Fact]
    public void Disconnected_ResetsPosition()
    {
        var e = EnteredLevel5At10Minutes();
        e.Disconnected();
        Assert.Equal("50%", e.Display(T0 + M(15)).Text);
    }

    [Fact]
    public void StepSeenAcrossGap_IsNotTreatedAsObserved()
    {
        var e = With(40);
        e.Observe(6, D, T0);
        e.Observe(5, D, T0 + M(60));   // the drop happened somewhere in the last hour
        Assert.Equal("50%", e.Display(T0 + M(60)).Text);
    }

    [Fact]
    public void StepSeenAfterDisconnect_IsNotTreatedAsObserved()
    {
        var e = With(40);
        e.Observe(2, D, T0);
        e.Disconnected();
        e.Observe(1, D, T0 + M(1));
        Assert.Equal("10%", e.Display(T0 + M(1)).Text);
    }

    [Fact]
    public void LoadedRatesOutsideRange_AreIgnored()
    {
        var e = new BatteryEstimator(new LearnedRates(TimeSpan.FromDays(10000), TimeSpan.FromSeconds(10)));
        Assert.Null(e.Rates.DischargeStep);
        Assert.Null(e.Rates.ChargeStep);
        e.Observe(5, D, T0);
        Assert.Null(e.TimeLeft(T0));
    }

    [Fact]
    public void OneLevelBounceAgainstDirection_IsIgnored()
    {
        var e = With(40);
        e.Observe(6, D, T0);
        e.Observe(5, D, T0 + M(1));    // a real step: position known from here
        e.Observe(6, D, T0 + M(2));    // noise (e.g. a voltage sag recovering under rumble)
        Assert.Equal(5, e.Level);
        e.Observe(5, D, T0 + M(3));
        Feed(e, 5, D, M(4), M(22));
        Assert.Equal("50%", e.Display(T0 + M(22)).Text);   // still counted from T0+1m, so past halfway
        Assert.Equal(M(40), e.Rates.DischargeStep);         // no short step learned from the bounce
    }

    [Fact]
    public void BatteryDisplay_Effective_IsOneBelowForUnder()
    {
        Assert.Equal(9, new BatteryDisplay(10, true).Effective);
        Assert.Equal(10, new BatteryDisplay(10, false).Effective);
    }
}

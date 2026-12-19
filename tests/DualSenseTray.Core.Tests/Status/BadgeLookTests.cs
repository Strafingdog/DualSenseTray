using DualSenseTray.Core.Protocol;
using DualSenseTray.Core.Status;
using static DualSenseTray.Core.Tests.Status.S;

namespace DualSenseTray.Core.Tests.Status;

public class BadgeLookTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

    [Fact] public void Look_OnBattery70() => Assert.Equal(new BadgeLook("70%", BadgeRing.None, false), BadgeLook.From(OnBattery70(null)));
    [Fact] public void Low20_IsAmber() => Assert.Equal(BadgeRing.Amber, BadgeLook.From(Make(percent: 20, level: 2)).Ring);
    [Fact] public void Low15_IsAmber() => Assert.Equal(BadgeRing.Amber, BadgeLook.From(Make(percent: 15, level: 1)).Ring);
    [Fact] public void Critical10_IsRed() => Assert.Equal(BadgeRing.Red, BadgeLook.From(Make(percent: 10, level: 1)).Ring);
    [Fact] public void Under10_IsRed() => Assert.Equal(new BadgeLook("Under 10%", BadgeRing.Red, false), BadgeLook.From(Make(percent: 10, under: true, level: 0)));
    [Fact] public void Look_Charging40() => Assert.Equal(new BadgeLook("40%", BadgeRing.None, false), BadgeLook.From(Charging40(null)));
    [Fact] public void Look_Full() => Assert.Equal(new BadgeLook("100%", BadgeRing.None, false), BadgeLook.From(S.Full));
    [Fact] public void Look_BluetoothUnknown() => Assert.Equal(new BadgeLook("?", BadgeRing.None, false), BadgeLook.From(BluetoothUnknown));
    [Fact] public void NotConnected_IsFadedDash() => Assert.Equal(new BadgeLook("\u2013", BadgeRing.None, true), BadgeLook.From(ControllerStatus.NotConnected));
    [Fact] public void LowWhileCharging_NoRing() => Assert.Equal(BadgeRing.None, BadgeLook.From(Make(percent: 10, level: 1, charge: ChargeState.Charging)).Ring);

    [Fact]
    public void Pulse_LastsFourSeconds()
    {
        Assert.True(BadgeLook.IsPulsing(T0, T0 + TimeSpan.FromSeconds(3.9)));
        Assert.False(BadgeLook.IsPulsing(T0, T0 + TimeSpan.FromSeconds(4.1)));
        Assert.False(BadgeLook.IsPulsing(null, T0));
    }
}

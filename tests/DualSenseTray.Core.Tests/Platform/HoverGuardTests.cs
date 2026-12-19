using DualSenseTray.Core.Platform;

namespace DualSenseTray.Core.Tests.Platform;

public class HoverGuardTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    private static readonly RectD Icon = new(3200, 1400, 24, 32);

    [Fact]
    public void CursorOverIcon_KeepsCard()
    {
        var g = new HoverGuard();
        Assert.False(g.ShouldHide(Icon, 3210, 1410, T0));
        Assert.False(g.ShouldHide(Icon, 3210, 1410, T0 + TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void CursorJustOutside_WithinMargin_KeepsCard() =>
        Assert.False(new HoverGuard().ShouldHide(Icon, 3198, 1410, T0 + TimeSpan.FromSeconds(5)));

    [Fact]
    public void CursorAway_HidesAfterOneSecond()
    {
        var g = new HoverGuard();
        Assert.False(g.ShouldHide(Icon, 100, 100, T0));
        Assert.False(g.ShouldHide(Icon, 100, 100, T0 + TimeSpan.FromMilliseconds(500)));
        Assert.True(g.ShouldHide(Icon, 100, 100, T0 + TimeSpan.FromMilliseconds(1000)));
    }

    [Fact]
    public void ComingBack_ResetsTheTimer()
    {
        var g = new HoverGuard();
        g.ShouldHide(Icon, 100, 100, T0);
        g.ShouldHide(Icon, 3210, 1410, T0 + TimeSpan.FromMilliseconds(600));
        Assert.False(g.ShouldHide(Icon, 100, 100, T0 + TimeSpan.FromMilliseconds(1200)));
    }
}

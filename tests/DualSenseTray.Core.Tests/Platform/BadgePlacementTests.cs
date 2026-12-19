using DualSenseTray.Core.Platform;

namespace DualSenseTray.Core.Tests.Platform;

public class BadgePlacementTests
{
    private static readonly RectD Taskbar = new(-3840, 1005, 2560, 48);
    private static readonly RectD Clock = new(-1358, 1005, 70, 48);
    private static readonly RectD[] WorkAreas = { new(0, 0, 3440, 1392), new(-3840, -387, 2560, 1392) };

    [Fact]
    public void Default_JustAboveTheSecondTaskbar_LeftOfItsClock() =>
        Assert.Equal((-1358d - 12 - 80, 1005d - 12 - 30), BadgePlacement.Default(Taskbar, Clock, 80, 30));

    [Fact]
    public void Default_NoClock_UsesTheTaskbarsRightEnd() =>
        Assert.Equal((-1280d - 12 - 80, 1005d - 12 - 30), BadgePlacement.Default(Taskbar, null, 80, 30));

    [Fact]
    public void SpotOnAScreenThatsGone_IsNotVisible() =>
        Assert.False(BadgePlacement.IsVisible(-6000, 500, 80, 30, WorkAreas));

    [Fact]
    public void HalfOffTheEdge_StillVisible() =>
        Assert.True(BadgePlacement.IsVisible(3440 - 40, 500, 80, 30, WorkAreas));

    [Fact]
    public void MostlyOffTheEdge_NotVisible() =>
        Assert.False(BadgePlacement.IsVisible(3440 - 16, 500, 80, 30, WorkAreas));
}

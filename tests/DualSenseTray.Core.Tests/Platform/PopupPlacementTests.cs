using DualSenseTray.Core.Platform;

namespace DualSenseTray.Core.Tests.Platform;

public class PopupPlacementTests
{
    private static readonly RectD Monitor = new(0, 0, 3440, 1440);
    private const double W = 340, H = 420;

    [Fact]
    public void BottomTaskbar_CentresOverIcon_AboveTaskbar()
    {
        var p = PopupPlacement.Place(new RectD(3200, 1400, 24, 32), new RectD(0, 0, 3440, 1392), Monitor, W, H);
        Assert.Equal((3042d, 960d), p);
    }

    [Fact]
    public void BottomTaskbar_IconNearRightEdge_Clamps()
    {
        var p = PopupPlacement.Place(new RectD(3420, 1400, 24, 32), new RectD(0, 0, 3440, 1392), Monitor, W, H);
        Assert.Equal((3088d, 960d), p);
    }

    [Fact]
    public void TopTaskbar_BelowTaskbar()
    {
        var p = PopupPlacement.Place(new RectD(3200, 8, 24, 32), new RectD(0, 48, 3440, 1392), Monitor, W, H);
        Assert.Equal((3042d, 60d), p);
    }

    [Fact]
    public void LeftTaskbar_RightOfTaskbar_CentredVertically_Clamped()
    {
        var p = PopupPlacement.Place(new RectD(8, 1300, 32, 24), new RectD(48, 0, 3392, 1440), Monitor, W, H);
        Assert.Equal((60d, 1008d), p);
    }

    [Fact]
    public void RightTaskbar_LeftOfTaskbar()
    {
        var p = PopupPlacement.Place(new RectD(3400, 700, 32, 24), new RectD(0, 0, 3392, 1440), Monitor, W, H);
        Assert.Equal((3392d - 340 - 12, 712d - 210), p);
    }

    private static readonly RectD Work = new(0, 0, 1000, 800);

    [Fact]
    public void NextTo_GoesAboveTheFloatingPill_NeverOverIt() =>
        Assert.Equal((415d, 592d), PopupPlacement.NextTo(new RectD(500, 700, 80, 30), Work, 250, 100));

    [Fact]
    public void NextTo_NoRoomAbove_GoesBelow() =>
        Assert.Equal((415d, 58d), PopupPlacement.NextTo(new RectD(500, 20, 80, 30), Work, 250, 100));

    [Fact]
    public void NextTo_StaysOnScreen() =>
        Assert.Equal((742d, 592d), PopupPlacement.NextTo(new RectD(950, 700, 80, 30), Work, 250, 100));

    [Fact]
    public void RectD_RightAndBottom()
    {
        var r = new RectD(10, 20, 30, 40);
        Assert.Equal(40, r.Right);
        Assert.Equal(60, r.Bottom);
    }
}

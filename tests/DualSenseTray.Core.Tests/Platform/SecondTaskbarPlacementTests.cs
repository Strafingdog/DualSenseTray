using DualSenseTray.Core.Platform;

namespace DualSenseTray.Core.Tests.Platform;

public class SecondTaskbarPlacementTests
{
    // A real second taskbar: 2560 wide, clock at the right, app buttons centred and ending at x = -2163.
    private static readonly RectD Taskbar = new(-3840, 1005, 2560, 48);
    private static readonly RectD Clock = new(-1358, 1005, 70, 48);
    private static readonly RectD[] Buttons = { new(-2957, 1005, 45, 48), new(-2207, 1005, 44, 48) };

    [Fact]
    public void SitsJustLeftOfTheClock() =>
        Assert.Equal(new RectD(-1398, 1005, 32, 48), SecondTaskbarPlacement.Slot(Taskbar, Clock, Buttons));

    [Fact]
    public void NoClock_SitsAtTheRightEnd() =>
        Assert.Equal(new RectD(-1320, 1005, 32, 48), SecondTaskbarPlacement.Slot(Taskbar, null, Buttons));

    [Fact]
    public void AppButtonsInTheWay_Hides() =>
        Assert.Null(SecondTaskbarPlacement.Slot(Taskbar, Clock, Buttons.Append(new RectD(-1420, 1005, 44, 48)).ToList()));

    [Fact]
    public void AutoHiddenTaskbar_SlidOffScreen_Hides()
    {
        var monitor = new RectD(-3840, -580, 3840, 2160);                 // bottom at 1580
        var hiddenBar = new RectD(-3840, 1576, 3840, 72);                  // slid down, mostly below the screen
        Assert.Null(SecondTaskbarPlacement.Slot(hiddenBar, null, Array.Empty<RectD>(), monitor: monitor));
    }

    [Fact]
    public void VisibleTaskbar_WithMonitorGiven_StillGetsASlot() =>
        Assert.NotNull(SecondTaskbarPlacement.Slot(new RectD(-3840, 1508, 3840, 72), null, Array.Empty<RectD>(), monitor: new RectD(-3840, -580, 3840, 2160)));

    [Fact]
    public void NoRoomLeftOfTheClock_Hides() =>
        Assert.Null(SecondTaskbarPlacement.Slot(new RectD(0, 0, 100, 48), new RectD(10, 0, 70, 48), Array.Empty<RectD>()));
}

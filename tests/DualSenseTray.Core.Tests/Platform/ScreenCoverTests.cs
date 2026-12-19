using DualSenseTray.Core.Platform;

namespace DualSenseTray.Core.Tests.Platform;

public class ScreenCoverTests
{
    private static readonly RectD Monitor = new(-3840, -580, 3840, 2160);

    [Fact] public void FullScreenWindow_Covers() => Assert.True(ScreenCover.IsFullScreen(Monitor, Monitor));
    [Fact] public void LargerBorderlessWindow_Covers() => Assert.True(ScreenCover.IsFullScreen(new RectD(-3848, -588, 3856, 2176), Monitor));
    [Fact] public void MaximisedWindow_LeavesTheTaskbar() => Assert.False(ScreenCover.IsFullScreen(new RectD(-3840, -580, 3840, 2088), Monitor));
    [Fact] public void WindowOnAnotherScreen_DoesNotCover() => Assert.False(ScreenCover.IsFullScreen(new RectD(0, 0, 3440, 1440), Monitor));
}

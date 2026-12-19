using DualSenseTray.Core.Platform;

namespace DualSenseTray.Core.Tests.Platform;

public class PanelToggleTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    private static DateTimeOffset Ms(int ms) => T0 + TimeSpan.FromMilliseconds(ms);

    [Fact]
    public void NeverShown_Opens() => Assert.True(PanelToggle.ShouldOpen(T0, null, null));

    [Fact]
    public void ClickThatJustClosedIt_DoesNotReopen() =>
        // Opened, looked at for 2 s, then the click on the icon deactivated (hid) it 100 ms ago.
        Assert.False(PanelToggle.ShouldOpen(Ms(2100), openedAt: T0, hiddenAt: Ms(2000)));

    [Fact]
    public void DoubleClick_KeepsItOpen() =>
        // The second click of a double-click hid it 300 ms after it opened: reopen.
        Assert.True(PanelToggle.ShouldOpen(Ms(350), openedAt: T0, hiddenAt: Ms(300)));

    [Fact]
    public void LaterClick_Opens() =>
        Assert.True(PanelToggle.ShouldOpen(Ms(3500), openedAt: T0, hiddenAt: Ms(2000)));
}

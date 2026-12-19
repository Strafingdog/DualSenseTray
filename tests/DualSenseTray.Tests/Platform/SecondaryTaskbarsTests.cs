using DualSenseTray.Platform;

namespace DualSenseTray.Tests.Platform;

/// <summary>Needs a second screen with "show my taskbar on all displays" on (as on the author's PC).</summary>
[Trait("Category", "Hardware")]
[Collection("SecondScreen")]   // one UI Automation search at a time, as in the app
public class SecondaryTaskbarsTests
{
    [Fact]
    public void FindsTheSecondTaskbar_AndItsClock()
    {
        var bars = SecondaryTaskbars.Find();
        Assert.NotEmpty(bars);
        var bar = bars[0];
        Assert.NotNull(bar.Clock);
        var c = bar.Clock!.Value;
        Assert.True(c.Left >= bar.Bounds.Left && c.Right <= bar.Bounds.Right, $"clock {c} outside taskbar {bar.Bounds}");
    }
}

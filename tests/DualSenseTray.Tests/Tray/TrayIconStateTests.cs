using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Status;
using DualSenseTray.Tray;

namespace DualSenseTray.Tests.Tray;

public class TrayIconStateTests
{
    private static readonly TrayIconModel Seventy = new(IconKind.Level, 0.7, Severity.Normal);

    [Fact]
    public void OnlyTalksToTheShellWhenSomethingChanged()
    {
        var s = new TrayIconState();
        Assert.Equal(TrayChange.Render, s.Next(Seventy, Theme.Dark, 16, "DualSense: 70%, on battery"));
        Assert.Equal(TrayChange.None, s.Next(Seventy, Theme.Dark, 16, "DualSense: 70%, on battery"));
        Assert.Equal(TrayChange.Tooltip, s.Next(Seventy, Theme.Dark, 16, "DualSense: 70%, charging"));
        Assert.Equal(TrayChange.Render, s.Next(Seventy, Theme.Light, 16, "DualSense: 70%, charging"));
        Assert.Equal(TrayChange.Render, s.Next(Seventy, Theme.Light, 20, "DualSense: 70%, charging"));
    }

    [Fact]
    public void Invalidate_ForcesARender() // e.g. after Explorer restarts
    {
        var s = new TrayIconState();
        s.Next(Seventy, Theme.Dark, 16, "t");
        s.Invalidate();
        Assert.Equal(TrayChange.Render, s.Next(Seventy, Theme.Dark, 16, "t"));
    }
}

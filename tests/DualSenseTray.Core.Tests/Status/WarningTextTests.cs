using DualSenseTray.Core.Status;

namespace DualSenseTray.Core.Tests.Status;

public class WarningTextTests
{
    [Fact]
    public void At20_WithTimeLeft() =>
        Assert.Equal(("DualSense battery at 20%", "About 1 h 10 min left."), WarningText.For(20, TimeSpan.FromMinutes(70)));

    [Fact]
    public void At10_NoEstimate() =>
        Assert.Equal(("DualSense battery at 10%", "Charge it soon."), WarningText.For(10, null));

    [Fact]
    public void PsAccessoriesLaunchFailed_SaysSoPlainly() =>
        Assert.Equal(("Couldn't open PlayStation Accessories", "Windows couldn't start it. Try reinstalling it from Sony's website."),
            WarningText.PsAccessoriesLaunchFailed());

    [Fact]
    public void At5_AlwaysPlugItIn() =>
        Assert.Equal(("DualSense battery at 5%", "Plug it in now."), WarningText.For(5, TimeSpan.FromMinutes(20)));
}

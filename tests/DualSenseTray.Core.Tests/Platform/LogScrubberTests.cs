using DualSenseTray.Core.Platform;

namespace DualSenseTray.Core.Tests.Platform;

public class LogScrubberTests
{
    [Fact]
    public void ReplacesTheUserProfilePath_AnyCase() =>
        Assert.Equal(@"could not save %USERPROFILE%\AppData\Roaming\DualSenseTray\settings.json (also %USERPROFILE%\x)",
            LogScrubber.Scrub(@"could not save C:\Users\Alex\AppData\Roaming\DualSenseTray\settings.json (also c:\users\alex\x)", @"C:\Users\Alex"));

    [Fact]
    public void NoProfile_LeavesMessageAlone() =>
        Assert.Equal("controller connected over Usb", LogScrubber.Scrub("controller connected over Usb", ""));
}

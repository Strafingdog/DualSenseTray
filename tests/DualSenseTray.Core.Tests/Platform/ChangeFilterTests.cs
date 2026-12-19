using DualSenseTray.Core.Platform;

namespace DualSenseTray.Core.Tests.Platform;

public class ChangeFilterTests
{
    [Fact]
    public void RepeatedMessage_IsLoggedOnce_UntilSomethingElseHappens()
    {
        var f = new ChangeFilter();
        Assert.True(f.IsNew("could not open"));
        Assert.False(f.IsNew("could not open"));
        Assert.True(f.IsNew("connected"));
        Assert.True(f.IsNew("could not open"));
    }
}

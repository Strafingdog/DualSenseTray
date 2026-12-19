using DualSenseTray.Platform;

namespace DualSenseTray.Tests.Platform;

public class ExitSignalTests
{
    [Fact]
    public void Signal_ReachesTheListeningCopy()
    {
        string name = "DualSenseTrayTest." + Guid.NewGuid().ToString("N");
        using var received = new ManualResetEventSlim(false);
        using var listener = ExitSignal.Listen(name, () => received.Set());

        Assert.True(ExitSignal.Send(name));
        Assert.True(received.Wait(2000));
    }

    [Fact]
    public void Signal_WithNobodyListening_ReturnsFalse() =>
        Assert.False(ExitSignal.Send("DualSenseTrayTest." + Guid.NewGuid().ToString("N")));
}

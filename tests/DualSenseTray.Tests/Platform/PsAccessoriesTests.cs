using System.IO;
using DualSenseTray.Platform;

namespace DualSenseTray.Tests.Platform;

[Collection("AppLog")]   // these tests write to the log: keep them off the user's real one
public class PsAccessoriesTests
{
    private readonly string _logDir = Path.Combine(Path.GetTempPath(), "DualSenseTrayTests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void TryOpen_BrokenExe_ReturnsFalse_NoThrow()
    {
        string dir = Path.Combine(Path.GetTempPath(), "DualSenseTrayTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string fake = Path.Combine(dir, "NotReally.exe");
        File.WriteAllText(fake, "not a program");
        try
        {
            using (AppLog.RedirectTo(_logDir)) Assert.False(PsAccessories.TryOpen(fake, "DualSenseTrayNoSuchProcess"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void TryOpen_MissingExe_ReturnsFalse() =>
        Assert.False(PsAccessories.TryOpen(@"C:\nope\missing.exe", "DualSenseTrayNoSuchProcess"));
}

using DualSenseTray.Platform;

namespace DualSenseTray.Tests.Platform;

public class RunKeyTests
{
    private const string Installed = @"C:\Users\x\AppData\Local\Programs\DualSenseTray\DualSenseTray.exe";
    private const string DevBuild = @"C:\src\DualSenseTray\bin\Debug\net10.0-windows\DualSenseTray.exe";

    [Theory]
    [InlineData(null, Installed, true)]                                  // no entry yet
    [InlineData("", Installed, true)]
    [InlineData("\"" + Installed + "\"", Installed, true)]               // already ours
    [InlineData("\"" + Installed + "\"", DevBuild, false)]               // a dev build must not steal the installed copy's entry
    [InlineData("\"" + DevBuild + "\"", Installed, false)]
    public void ShouldTakeOverOnStartup(string? existing, string exePath, bool expected) =>
        Assert.Equal(expected, RunKey.ShouldTakeOverOnStartup(existing, exePath));

    [Fact]
    public void MalformedExistingValue_IsLeftAlone_NoThrow() =>
        Assert.False(RunKey.ShouldTakeOverOnStartup("\"C:\\bad\0path.exe\"", Installed));

    [Fact]
    public void CommandFor_QuotesThePath() =>
        Assert.Equal("\"C:\\Users\\x\\AppData\\Local\\Programs\\DualSenseTray\\DualSenseTray.exe\"",
            RunKey.CommandFor(@"C:\Users\x\AppData\Local\Programs\DualSenseTray\DualSenseTray.exe"));
}

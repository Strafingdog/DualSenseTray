using DualSenseTray.Core.Platform;

namespace DualSenseTray.Core.Tests.Platform;

public class ThemeReaderTests
{
    [Fact]
    public void One_IsLight() => Assert.Equal(Theme.Light, ThemeReader.FromSystemUsesLightTheme(1));

    [Theory]
    [InlineData(0)]
    [InlineData(null)]
    [InlineData("x")]
    public void AnythingElse_IsDark(object? value) => Assert.Equal(Theme.Dark, ThemeReader.FromSystemUsesLightTheme(value));
}

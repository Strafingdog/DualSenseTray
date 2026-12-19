using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Status;
using DualSenseTray.Tray;

namespace DualSenseTray.Tests.Tray;

public class IconRendererTests
{
    private static byte[] Render(IconKind kind, double fill, Severity sev, Theme theme, int size = 16) =>
        Sta.Run(() => IconRenderer.RenderBgra(new TrayIconModel(kind, fill, sev), theme, size));

    private static (byte B, byte G, byte R, byte A) Pixel(byte[] bgra, int size, int x, int y)
    {
        int i = (y * size + x) * 4;
        return (bgra[i], bgra[i + 1], bgra[i + 2], bgra[i + 3]);
    }

    private static bool Near((byte B, byte G, byte R, byte A) p, string hex, int tolerance = 40)
    {
        int r = Convert.ToInt32(hex.Substring(1, 2), 16), g = Convert.ToInt32(hex.Substring(3, 2), 16), b = Convert.ToInt32(hex.Substring(5, 2), 16);
        return p.A > 128 && Math.Abs(p.R - r) <= tolerance && Math.Abs(p.G - g) <= tolerance && Math.Abs(p.B - b) <= tolerance;
    }

    private static IEnumerable<(byte B, byte G, byte R, byte A)> Pixels(byte[] bgra)
    {
        for (int i = 0; i < bgra.Length; i += 4) yield return (bgra[i], bgra[i + 1], bgra[i + 2], bgra[i + 3]);
    }

    [Theory]
    [InlineData(16)]
    [InlineData(20)]
    [InlineData(24)]
    [InlineData(32)]
    public void RendersExactSize(int size) =>
        Assert.Equal(size * size * 4, Render(IconKind.Level, 0.7, Severity.Normal, Theme.Dark, size).Length);

    [Fact]
    public void Tray16_FillsAtLeast12RowsAndTheFullWidth()
    {
        var px = Render(IconKind.Level, 1.0, Severity.Normal, Theme.Dark);
        int top = 16, bottom = -1, left = 16, right = -1;
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                if (Pixel(px, 16, x, y).A > 64)
                {
                    top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                    left = Math.Min(left, x); right = Math.Max(right, x);
                }
        Assert.True(bottom - top + 1 >= 12, $"glyph is {bottom - top + 1} rows tall");
        Assert.True(right - left + 1 >= 15, $"glyph is {right - left + 1} columns wide");
    }

    [Fact]
    public void ToHIcon_RejectsAMismatchedBuffer() =>
        Assert.Throws<ArgumentException>(() => IconRenderer.ToHIcon(new byte[10], 16));

    [Fact]
    public void Dark_Full_InteriorIsBlue() =>
        Assert.True(Near(Pixel(Render(IconKind.Level, 1.0, Severity.Normal, Theme.Dark), 16, 3, 9), "#3D9BFF"));

    [Fact]
    public void Dark_Low_HasAmber() =>
        Assert.Contains(Pixels(Render(IconKind.Level, 0.2, Severity.Low, Theme.Dark)), p => Near(p, "#FFB020"));

    [Fact]
    public void Dark_Disconnected_IsFaded() =>
        Assert.True(Pixels(Render(IconKind.Disconnected, 0, Severity.Normal, Theme.Dark)).Max(p => p.A) <= 0.4 * 255 + 8);

    [Fact]
    public void Light_OutlineIsNearBlack() =>
        Assert.Contains(Pixels(Render(IconKind.Level, 0.5, Severity.Normal, Theme.Light)), p => Near(p, "#1A1A1A"));

    [Fact]
    public void Charging_BoltIsBlue()
    {
        var p = Pixel(Render(IconKind.Charging, 0, Severity.Normal, Theme.Dark), 16, 8, 7);
        Assert.True(p.B > p.R + 60, $"pixel (8,7) was R{p.R} G{p.G} B{p.B} A{p.A}");
    }

    [Fact]
    public void Unknown_HasOpaqueOutline() =>
        Assert.Contains(Pixels(Render(IconKind.Unknown, 0, Severity.Normal, Theme.Dark)), p => Near(p, "#FFFFFF"));
}

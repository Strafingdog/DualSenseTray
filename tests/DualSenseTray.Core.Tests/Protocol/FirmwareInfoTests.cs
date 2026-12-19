using System.Text;
using DualSenseTray.Core.Protocol;

namespace DualSenseTray.Core.Tests.Protocol;

public class FirmwareInfoTests
{
    [Fact]
    public void Parse_Fixture_ReadsBuildDateAndVersion()
    {
        var info = FirmwareInfo.Parse(Fixtures.Feature20)!;
        Assert.Equal(new DateTime(2026, 3, 17, 16, 18, 15), info.Built);
        Assert.Equal(0x0641, info.UpdateVersion);
    }

    [Fact]
    public void DisplayText_ShowsVersionAndDate()
    {
        Assert.Equal("06.41 \u00B7 built 17 Mar 2026", FirmwareInfo.Parse(Fixtures.Feature20)!.DisplayText);
    }

    [Fact]
    public void Parse_SpacePaddedSingleDigitDay()
    {
        var report = Fixtures.Feature20;
        Encoding.ASCII.GetBytes("Mar  7 2026").CopyTo(report, 1);

        Assert.Equal(7, FirmwareInfo.Parse(report)!.Built.Day);
    }

    [Fact]
    public void Parse_WrongId_ReturnsNull()
    {
        var report = Fixtures.Feature20;
        report[0] = 0x21;
        Assert.Null(FirmwareInfo.Parse(report));
    }

    [Fact]
    public void Parse_TooShort_ReturnsNull()
    {
        Assert.Null(FirmwareInfo.Parse(Fixtures.Feature20.AsSpan(0, 45)));
    }

    [Fact]
    public void Parse_NotADate_ReturnsNull()
    {
        var report = Fixtures.Feature20;
        Encoding.ASCII.GetBytes("Xyz 99 abcd").CopyTo(report, 1);
        Assert.Null(FirmwareInfo.Parse(report));
    }
}

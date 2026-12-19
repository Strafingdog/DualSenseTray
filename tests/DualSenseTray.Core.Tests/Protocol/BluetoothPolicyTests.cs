using DualSenseTray.Core.Protocol;

namespace DualSenseTray.Core.Tests.Protocol;

public class BluetoothPolicyTests
{
    public static TheoryData<Transport, ReportMode?, bool, bool, bool> RequestCases => new()
    {
        { Transport.Bluetooth, ReportMode.Simple, true, false, true },
        { Transport.Bluetooth, null, true, false, true },
        { Transport.Bluetooth, ReportMode.Simple, false, false, false },
        { Transport.Bluetooth, ReportMode.Simple, true, true, false },
        { Transport.Bluetooth, ReportMode.Full, true, false, false },
        { Transport.Usb, ReportMode.Simple, true, false, false },
    };

    [Theory]
    [MemberData(nameof(RequestCases))]
    public void ShouldRequestFullMode(Transport t, ReportMode? lastMode, bool settingOn, bool alreadyRequested, bool expected)
    {
        Assert.Equal(expected, BluetoothPolicy.ShouldRequestFullMode(t, lastMode, settingOn, alreadyRequested));
    }

    public static TheoryData<Transport, ReportMode?, bool> InfoCases => new()
    {
        { Transport.Usb, null, true },
        { Transport.Bluetooth, ReportMode.Full, true },
        { Transport.Bluetooth, ReportMode.Simple, false },
        { Transport.Bluetooth, null, false },
    };

    [Theory]
    [MemberData(nameof(InfoCases))]
    public void MayReadInfoReports(Transport t, ReportMode? lastMode, bool expected)
    {
        Assert.Equal(expected, BluetoothPolicy.MayReadInfoReports(t, lastMode));
    }
}

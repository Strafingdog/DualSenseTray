using DualSenseTray.Core.Protocol;

namespace DualSenseTray.Core.Tests.Protocol;

public class BluetoothAddressTests
{
    [Fact]
    public void FromPairingReport_Fixture_ReversesBytes1To6()
    {
        Assert.Equal("12:34:56:78:9A:BC", BluetoothAddress.FromPairingReport(Fixtures.Feature09));
    }

    [Fact]
    public void FromPairingReport_WrongId_ReturnsNull()
    {
        var report = Fixtures.Feature09;
        report[0] = 0x0A;
        Assert.Null(BluetoothAddress.FromPairingReport(report));
    }

    [Fact]
    public void FromPairingReport_TooShort_ReturnsNull()
    {
        Assert.Null(BluetoothAddress.FromPairingReport(Fixtures.Feature09.AsSpan(0, 6)));
    }

    [Fact]
    public void FromInstanceId_BthEnumId_ReadsAddress()
    {
        Assert.Equal("12:34:56:78:9A:BC", BluetoothAddress.FromInstanceId(
            @"BTHENUM\{00001124-0000-1000-8000-00805F9B34FB}_VID&0002054C_PID&0CE6\8&2A7C3B1E&0&123456789ABC_C00000000"));
    }

    [Fact]
    public void FromInstanceId_RealPairedId_ReadsAddress()
    {
        Assert.Equal("12:34:56:78:9A:BC", BluetoothAddress.FromInstanceId(
            @"BTHENUM\{00001124-0000-1000-8000-00805F9B34FB}_VID&0002054C_PID&0CE6\B&1A2B3C4&0&123456789ABC_C00000000"));
    }

    [Fact]
    public void FromInstanceId_UsbId_ReturnsNull()
    {
        Assert.Null(BluetoothAddress.FromInstanceId(@"USB\VID_054C&PID_0CE6\8&1DC14B6F&0&7"));
    }
}

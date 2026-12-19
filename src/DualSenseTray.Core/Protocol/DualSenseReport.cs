namespace DualSenseTray.Core.Protocol;

public static class DualSenseReport
{
    private const int UsbLength = 64, UsbStatusIndex = 53;
    private const int BluetoothFullLength = 78, BluetoothStatusIndex = 54;

    /// <summary>Parses a DualSense input report, or returns null if it isn't one we understand.</summary>
    public static ControllerReading? Parse(ReadOnlySpan<byte> report, Transport transport)
    {
        if (report.IsEmpty) return null;

        if (transport == Transport.Usb)
            return report[0] == 0x01 && report.Length >= UsbLength ? FromStatus(report, UsbStatusIndex) : null;

        return report[0] switch
        {
            0x31 when report.Length >= BluetoothFullLength => FromStatus(report, BluetoothStatusIndex),
            0x01 => new ControllerReading(ReportMode.Simple, null, null, 0),
            _ => null,
        };
    }

    private static ControllerReading FromStatus(ReadOnlySpan<byte> report, int index)
    {
        byte status = report[index];
        var charge = (status >> 4) switch
        {
            0 => ChargeState.Discharging,
            1 => ChargeState.Charging,
            2 => ChargeState.Full,
            _ => ChargeState.Fault,
        };
        int level = charge == ChargeState.Full ? 10 : Math.Min(status & 0x0F, 10);
        return new ControllerReading(ReportMode.Full, level, charge, report[index + 1]);
    }
}

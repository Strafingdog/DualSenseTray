using DualSenseTray.Core.Battery;
using DualSenseTray.Core.Protocol;
using DualSenseTray.Core.Status;

namespace DualSenseTray.Core.Tests.Status;

internal static class S
{
    public static TimeSpan M(double minutes) => TimeSpan.FromMinutes(minutes);

    public static ControllerStatus Make(
        ConnectionKind connection = ConnectionKind.Usb, bool known = true, int percent = 70, bool under = false,
        int level = 7, ChargeState charge = ChargeState.Discharging, TimeSpan? left = null, TimeSpan? toFull = null,
        HeadsetState headset = HeadsetState.Unknown, FirmwareInfo? firmware = null, string? address = null) =>
        new(connection, known, new BatteryDisplay(percent, under), level, charge, left, toFull, headset, firmware, address);

    public static ControllerStatus BluetoothUnknown => Make(ConnectionKind.Bluetooth, known: false, percent: 0, level: 0);
    public static ControllerStatus Charging40(TimeSpan? toFull) => Make(percent: 40, level: 4, charge: ChargeState.Charging, toFull: toFull);
    public static ControllerStatus Full => Make(percent: 100, level: 10, charge: ChargeState.Full);
    public static ControllerStatus OnBattery70(TimeSpan? left) => Make(ConnectionKind.Bluetooth, percent: 70, left: left);
    public static ControllerStatus Fault70 => Make(percent: 70, charge: ChargeState.Fault);
}

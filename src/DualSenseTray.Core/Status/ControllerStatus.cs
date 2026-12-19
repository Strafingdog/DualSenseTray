using DualSenseTray.Core.Battery;
using DualSenseTray.Core.Protocol;

namespace DualSenseTray.Core.Status;

public enum ConnectionKind { None, Usb, Bluetooth }

public enum HeadsetState { Unknown, Nothing, Plugged, PluggedWithMic }

/// <summary>Everything the icon, hover card and panel show, as of one tick.</summary>
public sealed record ControllerStatus(
    ConnectionKind Connection,
    bool BatteryKnown,
    BatteryDisplay Battery,
    int Level,
    ChargeState Charge,
    TimeSpan? TimeLeft,
    TimeSpan? TimeToFull,
    HeadsetState Headset,
    FirmwareInfo? Firmware,
    string? Address)
{
    /// <summary>Whether "Read battery over Bluetooth" is on, so the copy can say "reading" instead of "turn it on".</summary>
    public bool BluetoothReadOn { get; init; }

    public static ControllerStatus NotConnected { get; } = new(
        ConnectionKind.None, false, default, 0, ChargeState.Discharging, null, null, HeadsetState.Unknown, null, null);

    /// <summary>Which of the six display states this status is in.</summary>
    internal DisplayState State =>
        Connection == ConnectionKind.None ? DisplayState.NotConnected
        : !BatteryKnown ? DisplayState.BatteryUnknown
        : Charge switch
        {
            ChargeState.Charging => DisplayState.Charging,
            ChargeState.Full => DisplayState.Full,
            ChargeState.Fault => DisplayState.Fault,
            _ => DisplayState.OnBattery,
        };
}

internal enum DisplayState { NotConnected, BatteryUnknown, Charging, Full, OnBattery, Fault }

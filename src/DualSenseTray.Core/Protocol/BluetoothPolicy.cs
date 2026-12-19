namespace DualSenseTray.Core.Protocol;

/// <summary>What the app may ask of the controller over Bluetooth.</summary>
public static class BluetoothPolicy
{
    /// <summary>Read feature 0x05 (switch to full reports) only over Bluetooth, only with the setting on, once per connection.</summary>
    public static bool ShouldRequestFullMode(Transport t, ReportMode? lastMode, bool settingOn, bool alreadyRequested) =>
        t == Transport.Bluetooth && lastMode != ReportMode.Full && settingOn && !alreadyRequested;

    /// <summary>Firmware (0x20) and address (0x09) reads: always on USB; over Bluetooth only once already in full mode.</summary>
    public static bool MayReadInfoReports(Transport t, ReportMode? lastMode) =>
        t == Transport.Usb || lastMode == ReportMode.Full;
}

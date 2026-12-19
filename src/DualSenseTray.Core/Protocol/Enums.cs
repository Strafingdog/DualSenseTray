namespace DualSenseTray.Core.Protocol;

public enum Transport { Usb, Bluetooth }

/// <summary>Full = report carries battery data (USB 0x01, Bluetooth 0x31); Simple = Bluetooth 0x01 cut-down report.</summary>
public enum ReportMode { Full, Simple }

public enum ChargeState { Discharging, Charging, Full, Fault }

public sealed record ControllerReading(ReportMode Mode, int? Level, ChargeState? Charge, byte JackFlags);

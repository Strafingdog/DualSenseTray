namespace DualSenseTray.Core.Settings;

/// <summary>User settings. Init properties with defaults so a partial file keeps the other defaults.</summary>
public sealed record AppSettings
{
    public bool WarnLowBattery { get; init; } = true;
    public bool StartWithWindows { get; init; } = true;

    /// <summary>On by default: Steam doesn't switch the controller to full mode outside games on this PC.</summary>
    public bool ReadBatteryOverBluetooth { get; init; } = true;
}

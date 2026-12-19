namespace DualSenseTray.Core.Settings;

/// <summary>User settings. Init properties with defaults so a partial file keeps the other defaults.</summary>
public sealed record AppSettings
{
    public bool WarnLowBattery { get; init; } = true;
    public bool StartWithWindows { get; init; } = true;

    /// <summary>On by default: Steam doesn't switch the controller to full mode outside games on this PC.</summary>
    public bool ReadBatteryOverBluetooth { get; init; } = true;

    /// <summary>Battery icon on every second taskbar (a full-screen game can cover the main one).</summary>
    public bool ShowOnSecondTaskbar { get; init; } = true;

    /// <summary>The draggable floating battery pill.</summary>
    public bool ShowFloatingBadge { get; init; }

    /// <summary>Where the pill was dragged to (physical pixels); null until it's moved.</summary>
    public double? FloatingBadgeX { get; init; }

    public double? FloatingBadgeY { get; init; }
}

namespace DualSenseTray.Core.Status;

public enum IconKind { Level, Charging, Unknown, Disconnected }

public enum Severity { Normal, Low, Critical }

/// <summary>What the tray icon draws: which glyph, how full, and in which colour band.</summary>
public sealed record TrayIconModel(IconKind Kind, double Fill, Severity Severity)
{
    public static TrayIconModel From(ControllerStatus s) => s.State switch
    {
        DisplayState.NotConnected => new(IconKind.Disconnected, 0, Severity.Normal),
        DisplayState.BatteryUnknown => new(IconKind.Unknown, 0, Severity.Normal),
        DisplayState.Charging => new(IconKind.Charging, 0, Severity.Normal),
        DisplayState.Full => new(IconKind.Level, 1.0, Severity.Normal),
        _ => new(IconKind.Level, FillOf(s), SeverityOf(s)),
    };

    private static double FillOf(ControllerStatus s) =>
        s.Battery.Under ? s.Battery.Percent / 200.0 : s.Battery.Percent / 100.0;

    private static Severity SeverityOf(ControllerStatus s) => s.Battery.Effective switch
    {
        <= 10 => Severity.Critical,
        <= 20 => Severity.Low,
        _ => Severity.Normal,
    };
}

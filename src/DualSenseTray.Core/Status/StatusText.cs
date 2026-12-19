namespace DualSenseTray.Core.Status;

public sealed record HoverText(string Title, string? Percent, string? Badge, string Line1, string? Line2);

/// <summary>All user-facing copy for the hover card, panel status line and icon tooltip.</summary>
public static class StatusText
{
    private const string Dot = " \u00B7 ";
    private const string Ellipsis = "\u2026";
    private const string Title = "DualSense";

    public static HoverText Hover(ControllerStatus s) => s.State switch
    {
        DisplayState.NotConnected => new(Title, null, null, "Not connected", "Connect it with a USB cable or Bluetooth"),
        DisplayState.BatteryUnknown when s.Connection == ConnectionKind.Usb =>
            new(Title, null, null, "Connected by USB cable", "Reading the battery" + Ellipsis),
        DisplayState.BatteryUnknown => new(Title, null, null, "Connected over Bluetooth",
            s.BluetoothReadOn
                ? "Reading the battery" + Ellipsis
                : "The battery shows once Steam or a game is running, or turn on Read battery over Bluetooth."),
        DisplayState.Charging => new(Title, s.Battery.Text, "Charging", ConnectionName(s.Connection), Capitalise(ToFull(s))),
        DisplayState.Full => new(Title, "100%", "Full", ConnectionName(s.Connection), null),
        DisplayState.Fault => new(Title, s.Battery.Text, null, "Not charging" + Dot + ConnectionName(s.Connection),
            "The controller reports a charging fault"),
        _ => new(Title, s.Battery.Text, null, "On battery" + Dot + ConnectionName(s.Connection), Capitalise(Left(s))),
    };

    public static string PanelStatusLine(ControllerStatus s) => s.State switch
    {
        DisplayState.NotConnected => "Not connected",
        DisplayState.BatteryUnknown when s.Connection == ConnectionKind.Usb => "Reading the battery" + Ellipsis,
        DisplayState.BatteryUnknown => "Battery unknown over Bluetooth",
        DisplayState.Charging => "Charging" + Dot + ToFull(s),
        DisplayState.Full => "Fully charged",
        DisplayState.Fault => "Not charging" + Dot + "charging fault",
        _ => "On battery" + Dot + Left(s),
    };

    public static string Tooltip(ControllerStatus s) => s.State switch
    {
        DisplayState.NotConnected => "DualSense: not connected",
        DisplayState.BatteryUnknown when s.Connection == ConnectionKind.Usb => "DualSense: reading the battery",
        DisplayState.BatteryUnknown => "DualSense: battery unknown",
        DisplayState.Charging => $"DualSense: {s.Battery.Text}, charging",
        DisplayState.Full => "DualSense: fully charged",
        DisplayState.Fault => $"DualSense: {s.Battery.Text}, not charging",
        _ => $"DualSense: {s.Battery.Text}, on battery",
    };

    /// <summary>Under an hour: nearest 5 min (at least 5). Otherwise nearest 10 min, as "5 h" or "1 h 30 min".</summary>
    public static string Duration(TimeSpan t)
    {
        double minutes = t.TotalMinutes;
        int rounded = minutes < 60
            ? Math.Max(5, (int)Math.Round(minutes / 5, MidpointRounding.AwayFromZero) * 5)
            : (int)Math.Round(minutes / 10, MidpointRounding.AwayFromZero) * 10;
        if (rounded < 60) return $"{rounded} min";
        int h = rounded / 60, m = rounded % 60;
        return m == 0 ? $"{h} h" : $"{h} h {m} min";
    }

    public static string ReadingBand(int level) => level >= 10 ? "100%" : $"{level * 10}-{level * 10 + 9}%";

    public static string ConnectionName(ConnectionKind c) => c == ConnectionKind.Bluetooth ? "Bluetooth" : "USB cable";

    // Lower-case fragments for the panel line; the hover card capitalises them.
    private static string Left(ControllerStatus s) =>
        s.TimeLeft is { } t ? $"about {Duration(t)} left" : "estimating time left" + Ellipsis;

    private static string ToFull(ControllerStatus s) => s.TimeToFull switch
    {
        null => "estimating time to full" + Ellipsis,
        { } t when t <= TimeSpan.Zero => "almost full",
        { } t => $"full in about {Duration(t)}",
    };

    private static string Capitalise(string text) => char.ToUpperInvariant(text[0]) + text[1..];
}

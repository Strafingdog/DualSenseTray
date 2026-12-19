namespace DualSenseTray.Core.Status;

public enum BadgeRing { None, Amber, Red }

/// <summary>What the floating battery pill shows: its text, the warning ring, and whether it's faded.</summary>
public sealed record BadgeLook(string Text, BadgeRing Ring, bool Faded)
{
    private static readonly TimeSpan PulseFor = TimeSpan.FromSeconds(4);

    public static BadgeLook From(ControllerStatus s)
    {
        var icon = TrayIconModel.From(s);
        return icon.Kind switch
        {
            IconKind.Disconnected => new("\u2013", BadgeRing.None, true),
            IconKind.Unknown => new("?", BadgeRing.None, false),
            IconKind.Charging => new(s.Battery.Text, BadgeRing.None, false),
            _ => new(s.Charge == Protocol.ChargeState.Full ? "100%" : s.Battery.Text, icon.Severity switch
            {
                Severity.Critical => BadgeRing.Red,
                Severity.Low => BadgeRing.Amber,
                _ => BadgeRing.None,
            }, false),
        };
    }

    /// <summary>The red pulse runs for 4 s after a low-battery warning fires.</summary>
    public static bool IsPulsing(DateTimeOffset? warnedAt, DateTimeOffset now) =>
        warnedAt is { } at && now - at < PulseFor;
}

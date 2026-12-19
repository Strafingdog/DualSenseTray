namespace DualSenseTray.Core.Status;

public sealed record PanelRow(string Label, string Value, bool Monospace = false);

public sealed record PanelWarning(string Title, string Body);

/// <summary>What the click panel shows: header figure, status line and the detail rows.</summary>
public sealed record PanelModel(string? Percent, string StatusLine, IReadOnlyList<PanelRow> Rows, bool Connected, bool ShowPsAccessoriesButton)
{
    /// <summary>Shown in the footer instead of the button when Sony's app can't be found. No web address: Sony's site may move.</summary>
    public PanelWarning? PsAccessoriesWarning { get; init; }

    private static readonly PanelWarning PsAccessoriesNotFound = new("PlayStation Accessories not found",
        "Firmware updates need Sony's PlayStation Accessories app, which isn't installed on this PC. " +
        "Install it from Sony's website, then open this panel again.");

    public static PanelModel From(ControllerStatus s, bool psAccessoriesInstalled) =>
        Build(s, psAccessoriesInstalled) with { PsAccessoriesWarning = psAccessoriesInstalled ? null : PsAccessoriesNotFound };

    private static PanelModel Build(ControllerStatus s, bool psAccessoriesInstalled)
    {
        string status = StatusText.PanelStatusLine(s);
        if (s.Connection == ConnectionKind.None)
            return new PanelModel(null, status, Array.Empty<PanelRow>(), false, psAccessoriesInstalled);

        var rows = new List<PanelRow>();
        if (s.BatteryKnown) rows.Add(new("Controller reading", StatusText.ReadingBand(s.Level)));
        rows.Add(new("Connection", StatusText.ConnectionName(s.Connection)));
        if (HeadsetText(s.Headset) is { } headset) rows.Add(new("Headset jack", headset));
        if (s.Firmware is { } fw) rows.Add(new("Firmware", fw.DisplayText));
        if (s.Address is { } address) rows.Add(new("Controller address", address, Monospace: true));

        string? percent = s.BatteryKnown ? s.Battery.Text : null;
        return new PanelModel(percent, status, rows, true, psAccessoriesInstalled);
    }

    private static string? HeadsetText(HeadsetState h) => h switch
    {
        HeadsetState.Nothing => "Nothing plugged in",
        HeadsetState.Plugged => "Headphones plugged in",
        HeadsetState.PluggedWithMic => "Headset with mic plugged in",
        _ => null,
    };
}

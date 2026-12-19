namespace DualSenseTray.Tray;

/// <summary>Path data in a 16-unit square, from the approved mockup (docs/mockups/tray-icon.html, design A).</summary>
public static class ControllerGlyph
{
    public const string Body =
        "M4.2 3.5H11.8C13.4 3.5 14.4 4.6 14.8 6.4L15.6 11.2C15.9 12.9 14.4 13.9 13.2 12.9L11.4 11.2H4.6L2.8 12.9" +
        "C1.6 13.9 0.1 12.9 0.4 11.2L1.2 6.4C1.6 4.6 2.6 3.5 4.2 3.5Z";

    public const string Bolt = "M8.9 4.6 6.4 8H8L7.1 10.6 9.6 7.2H8Z";

    public const double Stroke = 1.2;

    /// <summary>Vertical centre of Body; the tray icon is stretched about it.</summary>
    public const double CentreY = 8.45;

    /// <summary>The tray icon is 12% taller than the mockup glyph (asked for after the walkthrough: "a tad small").</summary>
    public const double TrayHeightStretch = 1.12;
}

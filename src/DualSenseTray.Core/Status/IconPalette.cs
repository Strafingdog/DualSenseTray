using DualSenseTray.Core.Platform;

namespace DualSenseTray.Core.Status;

/// <summary>Tray icon colours per taskbar theme (from the approved mockup).</summary>
public sealed record IconPalette(string Base, string Blue, string Amber, string Red, double DisconnectedOpacity)
{
    private static readonly IconPalette Dark = new("#FFFFFF", "#3D9BFF", "#FFB020", "#FF5A5F", 0.4);
    private static readonly IconPalette Light = new("#1A1A1A", "#0062C4", "#C77800", "#D42A2A", 0.4);

    public static IconPalette For(Theme t) => t == Theme.Light ? Light : Dark;
}

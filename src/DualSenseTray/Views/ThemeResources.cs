using System.Windows;
using System.Windows.Media;
using DualSenseTray.Core.Platform;

namespace DualSenseTray.Views;

/// <summary>Light and dark colours for the hover card and panel (values from docs/mockups/hover-and-panel.html).</summary>
public static class ThemeResources
{
    private static readonly Dictionary<string, object> Dark = Build(
        ("Surface", "#2B2B2B"), ("Edge", "#3A3A3A"), ("Footer", "#232323"), ("Ink", "#FFFFFF"), ("Muted", "#9DA3AB"),
        ("Divider", "#3A3A3A"), ("Accent", "#0070D1"), ("SwitchOff", "#5A5A5A"), ("PillBack", "#163A63"), ("PillInk", "#8CC4FF"), ("WarnInk", "#FFB020"));

    private static readonly Dictionary<string, object> Light = Build(
        ("Surface", "#FBFBFB"), ("Edge", "#E0E0E0"), ("Footer", "#F2F2F2"), ("Ink", "#1A1A1A"), ("Muted", "#6B7280"),
        ("Divider", "#E6E6E6"), ("Accent", "#0062C4"), ("SwitchOff", "#C8C8C8"), ("PillBack", "#E3EFFF"), ("PillInk", "#0062C4"), ("WarnInk", "#B86E00"));

    static ThemeResources()
    {
        Dark["ShadowOpacity"] = 0.45;
        Light["ShadowOpacity"] = 0.18;
    }

    public static void Apply(FrameworkElement root, Theme theme)
    {
        foreach (var (key, value) in theme == Theme.Light ? Light : Dark) root.Resources[key] = value;
    }

    private static Dictionary<string, object> Build(params (string Key, string Hex)[] colours)
    {
        var d = new Dictionary<string, object>();
        foreach (var (key, hex) in colours)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            d[key] = brush;
        }
        return d;
    }
}

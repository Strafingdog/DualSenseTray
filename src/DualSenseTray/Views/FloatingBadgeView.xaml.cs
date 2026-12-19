using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Status;

namespace DualSenseTray.Views;

/// <summary>The floating battery pill: controller glyph, percentage, and a warning ring that pulses when a warning fires.</summary>
public partial class FloatingBadgeView : UserControl
{
    private static readonly SolidColorBrush Amber = Frozen("#FFB020");
    private static readonly SolidColorBrush Red = Frozen("#FF5A5F");

    public FloatingBadgeView() => InitializeComponent();

    public void Show(BadgeLook look, TrayIconModel icon, Theme theme, bool pulsing)
    {
        ThemeResources.Apply(this, theme);
        Resources["BadgeBack"] = Frozen(theme == Theme.Light ? "#FBFBFB" : "#EB202020");
        Resources["BadgeEdge"] = Frozen(theme == Theme.Light ? "#E0E0E0" : "#3D3D3D");
        Glyph.Set(icon, IconPalette.For(theme));
        PercentText.Text = look.Text;
        Pill.Opacity = look.Faded ? 0.55 : 1.0;

        var ring = pulsing ? BadgeRing.Red : look.Ring;
        Ring.Visibility = ring == BadgeRing.None ? Visibility.Collapsed : Visibility.Visible;
        Ring.BorderBrush = ring == BadgeRing.Red ? Red : Amber;

        if (pulsing)
        {
            Ring.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, 0.25, TimeSpan.FromMilliseconds(450))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
            });
        }
        else
        {
            Ring.BeginAnimation(OpacityProperty, null);
            Ring.Opacity = 1.0;
        }
    }

    private static SolidColorBrush Frozen(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }
}

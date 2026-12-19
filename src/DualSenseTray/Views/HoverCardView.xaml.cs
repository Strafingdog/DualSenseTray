using System.Windows;
using System.Windows.Controls;
using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Status;

namespace DualSenseTray.Views;

public partial class HoverCardView : UserControl
{
    public HoverCardView() => InitializeComponent();

    public void Show(HoverText text, TrayIconModel icon, Theme theme)
    {
        ThemeResources.Apply(this, theme);
        Glyph.Set(icon, IconPalette.For(theme));

        TitleText.Text = text.Title;
        bool hasPercent = text.Percent is not null;
        PercentRow.Visibility = hasPercent ? Visibility.Visible : Visibility.Collapsed;
        PercentText.Text = text.Percent ?? "";
        Badge.Visibility = text.Badge is null ? Visibility.Collapsed : Visibility.Visible;
        BadgeText.Text = text.Badge ?? "";

        // Without a percentage, the first line is the headline.
        Line1Text.Text = text.Line1;
        Line1Text.FontSize = hasPercent ? 12 : 15;
        Line1Text.FontWeight = hasPercent ? FontWeights.Normal : FontWeights.SemiBold;
        Line1Text.Opacity = hasPercent ? 0.85 : 1;

        Line2Text.Text = text.Line2 ?? "";
        Line2Text.Visibility = text.Line2 is null ? Visibility.Collapsed : Visibility.Visible;
    }
}

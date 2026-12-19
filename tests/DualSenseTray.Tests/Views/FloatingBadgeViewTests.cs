using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Status;
using DualSenseTray.Views;

namespace DualSenseTray.Tests.Views;

public class FloatingBadgeViewTests
{
    private static readonly TrayIconModel Icon = new(IconKind.Level, 0.7, Severity.Normal);

    private static T With<T>(BadgeLook look, bool pulsing, Func<FloatingBadgeView, T> read) => Sta.Run(() =>
    {
        var v = new FloatingBadgeView();
        v.Show(look, Icon, Theme.Dark, pulsing);
        return read(v);
    });

    [Fact]
    public void ShowsThePercentage() =>
        Assert.Equal("70%", With(new BadgeLook("70%", BadgeRing.None, false), false, v => ((TextBlock)v.FindName("PercentText")).Text));

    [Fact]
    public void RedRing_ShownInRed() =>
        Assert.Equal((Visibility.Visible, "#FFFF5A5F"), With(new BadgeLook("10%", BadgeRing.Red, false), false, v =>
        {
            var ring = (Border)v.FindName("Ring");
            return (ring.Visibility, ((SolidColorBrush)ring.BorderBrush).Color.ToString());
        }));

    [Fact]
    public void NoRing_Collapsed() =>
        Assert.Equal(Visibility.Collapsed, With(new BadgeLook("70%", BadgeRing.None, false), false, v => ((Border)v.FindName("Ring")).Visibility));

    [Fact]
    public void NotConnected_IsFaded() =>
        Assert.Equal(0.55, With(new BadgeLook("\u2013", BadgeRing.None, true), false, v => ((FrameworkElement)v.FindName("Pill")).Opacity), 3);

    [Fact]
    public void Pulsing_AnimatesARedRing() =>
        Assert.Equal((Visibility.Visible, true), With(new BadgeLook("10%", BadgeRing.Red, false), true, v =>
        {
            var ring = (Border)v.FindName("Ring");
            return (ring.Visibility, ring.HasAnimatedProperties);
        }));
}

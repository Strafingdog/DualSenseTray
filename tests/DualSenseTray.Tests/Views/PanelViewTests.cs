using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Settings;
using DualSenseTray.Core.Status;
using DualSenseTray.Views;

namespace DualSenseTray.Tests.Views;

public class PanelViewTests
{
    private static readonly PanelModel Model = new("70%", "On battery", new[]
    {
        new PanelRow("Connection", "Bluetooth"),
        new PanelRow("Controller address", "12:34:56:78:9A:BC", Monospace: true),
    }, Connected: true, ShowPsAccessoriesButton: true);

    private static PanelView Laid()
    {
        var v = new PanelView();
        v.Show(Model, new AppSettings(), new TrayIconModel(IconKind.Level, 0.7, Severity.Normal), Theme.Dark);
        v.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        v.Arrange(new Rect(v.DesiredSize));
        v.UpdateLayout();
        return v;
    }

    private static IEnumerable<T> All<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T t) yield return t;
            foreach (var d in All<T>(child)) yield return d;
        }
    }

    [Fact]
    public void PsAccessoriesMissing_FooterShowsTheWarning_NotTheButton()
    {
        var (warning, button, footer) = Sta.Run(() =>
        {
            var v = new PanelView();
            v.Show(Model with { ShowPsAccessoriesButton = false, PsAccessoriesWarning = new("PlayStation Accessories not found", "body") },
                new AppSettings(), new TrayIconModel(IconKind.Level, 0.7, Severity.Normal), Theme.Dark);
            return (((FrameworkElement)v.FindName("PsWarning")).Visibility,
                    ((FrameworkElement)v.FindName("PsButton")).Visibility,
                    ((FrameworkElement)v.FindName("Footer")).Visibility);
        });
        Assert.Equal(Visibility.Visible, warning);
        Assert.Equal(Visibility.Collapsed, button);
        Assert.Equal(Visibility.Visible, footer);
    }

    [Fact]
    public void OtherScreensSwitches_ReflectSettings_AndKeepTheBadgePosition()
    {
        var (secondOn, floatingOn, raised, hasHeading) = Sta.Run(() =>
        {
            var v = new PanelView();
            var settings = new AppSettings { ShowOnSecondTaskbar = true, ShowFloatingBadge = true, FloatingBadgeX = -1450, FloatingBadgeY = 963 };
            v.Show(Model, settings, new TrayIconModel(IconKind.Level, 0.7, Severity.Normal), Theme.Dark);
            AppSettings? got = null;
            v.SettingsChanged += s => got = s;
            var second = (System.Windows.Controls.Primitives.ToggleButton)v.FindName("SecondTaskbarSwitch");
            var floating = (System.Windows.Controls.Primitives.ToggleButton)v.FindName("FloatingBadgeSwitch");
            bool s1 = second.IsChecked == true, f1 = floating.IsChecked == true;
            second.IsChecked = false;
            v.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            v.Arrange(new Rect(v.DesiredSize));
            return (s1, f1, got, All<TextBlock>(v).Any(t => t.Text == "Other screens"));
        });
        Assert.True(secondOn);
        Assert.True(floatingOn);
        Assert.NotNull(raised);
        Assert.False(raised!.ShowOnSecondTaskbar);
        Assert.Equal(-1450, raised.FloatingBadgeX);
        Assert.True(hasHeading);
    }

    [Fact]
    public void HeaderGlyph_Is92px_LikeTheMockup() =>
        Assert.Equal(92, Sta.Run(() => ((FrameworkElement)new PanelView().FindName("HeroGlyph")).Width));

    [Fact]
    public void Address_IsInAMonospaceFont() =>
        Assert.Contains("Consolas", Sta.Run(() =>
            All<TextBlock>(Laid()).First(t => t.Text == "12:34:56:78:9A:BC").FontFamily.Source));

    [Fact]
    public void Footer_LabelAndButton_HaveBreathingRoom()
    {
        var (gap, clipped) = Sta.Run(() =>
        {
            var v = Laid();
            var label = (TextBlock)v.FindName("FirmwareLabel");
            var button = (FrameworkElement)v.FindName("PsButton");
            double labelRight = label.TranslatePoint(new Point(0, 0), v).X + label.ActualWidth;
            double buttonLeft = button.TranslatePoint(new Point(0, 0), v).X;
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double textWidth = label.DesiredSize.Width - label.Margin.Left - label.Margin.Right;   // DesiredSize includes the margin
            return (buttonLeft - labelRight, textWidth > label.ActualWidth + 0.5);
        });
        Assert.False(clipped, "the 'Firmware updates' label is cut off");
        Assert.True(gap >= 12, $"gap between label and button is {gap:N1} px");   // was about 3 px
    }
}

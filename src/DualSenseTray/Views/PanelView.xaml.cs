using System.Windows;
using System.Windows.Controls;
using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Settings;
using DualSenseTray.Core.Status;

namespace DualSenseTray.Views;

public partial class PanelView : UserControl
{
    /// <summary>The header glyph on the blue gradient: white outline, near-white fill.</summary>
    private static readonly IconPalette HeroPalette = new("#FFFFFF", "#EBFFFFFF", "#FFB020", "#FF6B70", 0.5);

    private bool _updating;
    private AppSettings _shown = new();

    public PanelView()
    {
        InitializeComponent();
        foreach (var s in new[] { WarnSwitch, StartupSwitch, BluetoothSwitch, SecondTaskbarSwitch, FloatingBadgeSwitch })
        {
            s.Checked += (_, _) => RaiseSettings();
            s.Unchecked += (_, _) => RaiseSettings();
        }
        PsButton.Click += (_, _) => OpenPsAccessoriesRequested?.Invoke();
    }

    public event Action<AppSettings>? SettingsChanged;
    public event Action? OpenPsAccessoriesRequested;

    public void Show(PanelModel model, AppSettings settings, TrayIconModel icon, Theme theme)
    {
        ThemeResources.Apply(this, theme);
        Refresh(model, settings, icon);
    }

    public void Refresh(PanelModel model, AppSettings settings, TrayIconModel icon)
    {
        HeroGlyph.Set(icon, HeroPalette);
        PercentText.ClearValue(TextBlock.LineHeightProperty);

        if (!model.Connected)
        {
            PercentText.Text = "No controller connected";
            PercentText.FontSize = 20;
            PercentText.LineHeight = 24;
            StatusText.Text = "Connect it with a USB cable, or turn it on if it's paired over Bluetooth.";
        }
        else if (model.Percent is null)
        {
            PercentText.Text = model.StatusLine;
            PercentText.FontSize = 20;
            PercentText.LineHeight = 24;
            StatusText.Text = settings.ReadBatteryOverBluetooth
                ? "Reading the battery\u2026"
                : "Turn on Read battery over Bluetooth below, or start Steam or a game.";
        }
        else
        {
            PercentText.Text = model.Percent;
            PercentText.FontSize = 38;
            StatusText.Text = model.StatusLine;
        }

        RowsList.ItemsSource = model.Rows;
        RowsList.Visibility = model.Rows.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        // Sony's app found: the button. Not found: say so plainly instead (no web address; Sony's site may move).
        PsRow.Visibility = model.ShowPsAccessoriesButton ? Visibility.Visible : Visibility.Collapsed;
        PsWarning.Visibility = model.PsAccessoriesWarning is null ? Visibility.Collapsed : Visibility.Visible;
        PsWarningTitle.Text = model.PsAccessoriesWarning?.Title ?? "";
        PsWarningBody.Text = model.PsAccessoriesWarning?.Body ?? "";
        PsButton.Visibility = model.ShowPsAccessoriesButton ? Visibility.Visible : Visibility.Collapsed;
        Footer.Visibility = Visibility.Visible;

        _updating = true;
        _shown = settings;
        SecondTaskbarSwitch.IsChecked = settings.ShowOnSecondTaskbar;
        FloatingBadgeSwitch.IsChecked = settings.ShowFloatingBadge;
        WarnSwitch.IsChecked = settings.WarnLowBattery;
        StartupSwitch.IsChecked = settings.StartWithWindows;
        BluetoothSwitch.IsChecked = settings.ReadBatteryOverBluetooth;
        _updating = false;
    }

    private void RaiseSettings()
    {
        if (_updating) return;
        // Start from the settings last shown, so values with no switch here (the pill's position) are kept.
        SettingsChanged?.Invoke(_shown with
        {
            WarnLowBattery = WarnSwitch.IsChecked == true,
            StartWithWindows = StartupSwitch.IsChecked == true,
            ReadBatteryOverBluetooth = BluetoothSwitch.IsChecked == true,
            ShowOnSecondTaskbar = SecondTaskbarSwitch.IsChecked == true,
            ShowFloatingBadge = FloatingBadgeSwitch.IsChecked == true,
        });
    }
}

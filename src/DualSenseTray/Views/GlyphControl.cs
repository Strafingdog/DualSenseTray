using System.Windows;
using System.Windows.Media;
using DualSenseTray.Core.Status;
using DualSenseTray.Tray;

namespace DualSenseTray.Views;

/// <summary>The controller glyph at any size (52 px in the hover card, 92 px in the panel header).</summary>
public sealed class GlyphControl : FrameworkElement
{
    private TrayIconModel _model = new(IconKind.Disconnected, 0, Severity.Normal);
    private IconPalette _palette = IconPalette.For(Core.Platform.Theme.Dark);

    public void Set(TrayIconModel model, IconPalette palette)
    {
        _model = model;
        _palette = palette;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double scale = Math.Min(ActualWidth, ActualHeight) / 16.0;
        if (scale <= 0) return;
        dc.PushTransform(new ScaleTransform(scale, scale));
        IconRenderer.DrawGlyph(dc, _model, _palette, stroke: 1.0);
        dc.Pop();
    }
}

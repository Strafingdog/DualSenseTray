using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Status;
using static DualSenseTray.Interop.NativeShell;

namespace DualSenseTray.Tray;

/// <summary>Draws the tray icon (controller that fills like a battery) and turns it into an HICON.</summary>
public static class IconRenderer
{
    private static readonly Geometry Body = Freeze(Geometry.Parse(ControllerGlyph.Body));
    private static readonly Geometry Bolt = Freeze(Geometry.Parse(ControllerGlyph.Bolt));

    /// <summary>Straight (not premultiplied) BGRA pixels, top-down, sizePx x sizePx.</summary>
    public static byte[] RenderBgra(TrayIconModel m, Theme t, int sizePx)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(sizePx / 16.0, sizePx / 16.0));
            // The glyph already spans the full width; in the tray it's stretched to use more of the square's height.
            dc.PushTransform(new ScaleTransform(1.0, ControllerGlyph.TrayHeightStretch, 8, ControllerGlyph.CentreY));
            DrawGlyph(dc, m, IconPalette.For(t), ControllerGlyph.Stroke);
            dc.Pop();
            dc.Pop();
        }

        var bitmap = new RenderTargetBitmap(sizePx, sizePx, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var pixels = new byte[sizePx * sizePx * 4];
        bitmap.CopyPixels(pixels, sizePx * 4, 0);
        Unpremultiply(pixels);
        return pixels;
    }

    /// <summary>A 32-bpp HICON from straight BGRA pixels. The caller destroys it with DestroyIcon.</summary>
    public static IntPtr ToHIcon(byte[] bgra, int sizePx)
    {
        if (sizePx <= 0 || bgra.Length != sizePx * sizePx * 4)
            throw new ArgumentException($"Expected {sizePx}x{sizePx} BGRA pixels ({sizePx * sizePx * 4} bytes), got {bgra.Length}.", nameof(bgra));
        var header = new BITMAPINFOHEADER
        {
            biSize = Marshal.SizeOf<BITMAPINFOHEADER>(),
            biWidth = sizePx,
            biHeight = -sizePx,   // top-down
            biPlanes = 1,
            biBitCount = 32,
        };
        IntPtr color = CreateDIBSection(IntPtr.Zero, ref header, 0, out IntPtr bits, IntPtr.Zero, 0);
        if (color == IntPtr.Zero) return IntPtr.Zero;
        Marshal.Copy(bgra, 0, bits, bgra.Length);
        // An all-zero AND mask: the colour bitmap's alpha decides everything. (Rows are padded to 16 bits.)
        IntPtr mask = CreateBitmap(sizePx, sizePx, 1, 1, new byte[(sizePx + 15) / 16 * 2 * sizePx]);
        try
        {
            var info = new ICONINFO { fIcon = true, hbmMask = mask, hbmColor = color };
            return CreateIconIndirect(ref info);
        }
        finally
        {
            DeleteObject(color);
            DeleteObject(mask);
        }
    }

    /// <summary>Draws the glyph in the 16-unit space; callers scale. Also used for the larger glyphs in the hover card and panel.</summary>
    public static void DrawGlyph(DrawingContext dc, TrayIconModel m, IconPalette p, double stroke)
    {
        var baseBrush = BrushOf(p.Base);
        var blue = BrushOf(p.Blue);
        switch (m.Kind)
        {
            case IconKind.Disconnected:
                dc.PushOpacity(p.DisconnectedOpacity);
                Outline(dc, baseBrush, stroke);
                dc.Pop();
                break;

            case IconKind.Charging:
                Outline(dc, baseBrush, stroke);
                dc.DrawGeometry(blue, null, Bolt);
                break;

            case IconKind.Unknown:
                Outline(dc, baseBrush, stroke);
                var text = new FormattedText("?", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                    7.5, baseBrush, 1.0);
                dc.DrawText(text, new Point(8 - text.Width / 2, 7.4 - text.Height / 2));
                break;

            default:
                var severity = m.Severity switch
                {
                    Severity.Critical => BrushOf(p.Red),
                    Severity.Low => BrushOf(p.Amber),
                    _ => blue,
                };
                dc.PushClip(Body);
                dc.DrawRectangle(severity, null, new Rect(0, 0, 0.4 + 15.2 * Math.Clamp(m.Fill, 0, 1), 16));
                dc.Pop();
                Outline(dc, m.Severity == Severity.Normal ? baseBrush : severity, stroke);
                break;
        }
    }

    private static void Outline(DrawingContext dc, Brush brush, double stroke) =>
        dc.DrawGeometry(null, new Pen(brush, stroke) { LineJoin = PenLineJoin.Round }, Body);

    private static SolidColorBrush BrushOf(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    private static Geometry Freeze(Geometry g)
    {
        g.Freeze();
        return g;
    }

    private static void Unpremultiply(byte[] px)
    {
        for (int i = 0; i < px.Length; i += 4)
        {
            int a = px[i + 3];
            if (a is 0 or 255) continue;
            px[i] = (byte)Math.Min(255, px[i] * 255 / a);
            px[i + 1] = (byte)Math.Min(255, px[i + 1] * 255 / a);
            px[i + 2] = (byte)Math.Min(255, px[i + 2] * 255 / a);
        }
    }
}

using DualSenseTray.Core.Platform;
using DualSenseTray.Core.Status;

namespace DualSenseTray.Tray;

public enum TrayChange { None, Tooltip, Render }

/// <summary>Decides how much the tray icon needs: nothing, a new tooltip, or a fresh icon. Avoids a call to Explorer every tick.</summary>
public sealed class TrayIconState
{
    private (TrayIconModel Model, Theme Theme, int Size)? _icon;
    private string? _tooltip;

    public TrayChange Next(TrayIconModel model, Theme theme, int size, string tooltip)
    {
        var key = (model, theme, size);
        if (_icon != key)
        {
            _icon = key;
            _tooltip = tooltip;
            return TrayChange.Render;
        }
        if (_tooltip != tooltip)
        {
            _tooltip = tooltip;
            return TrayChange.Tooltip;
        }
        return TrayChange.None;
    }

    /// <summary>Forget what was shown (theme, DPI or taskbar changed), so the next call re-renders.</summary>
    public void Invalidate()
    {
        _icon = null;
        _tooltip = null;
    }
}

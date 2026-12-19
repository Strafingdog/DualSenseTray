namespace DualSenseTray.Core.Platform;

/// <summary>
/// Safety net for the hover card: the shell's "pointer left" message can be missed (e.g. Explorer restarting mid-hover),
/// and the card is always-on-top. Hide it once the pointer has been away from the icon for a second.
/// </summary>
public sealed class HoverGuard
{
    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(1);
    private const double Margin = 4;
    private DateTimeOffset? _awaySince;

    public bool ShouldHide(RectD icon, double cursorX, double cursorY, DateTimeOffset now)
    {
        bool over = cursorX >= icon.Left - Margin && cursorX <= icon.Right + Margin
                 && cursorY >= icon.Top - Margin && cursorY <= icon.Bottom + Margin;
        if (over)
        {
            _awaySince = null;
            return false;
        }
        _awaySince ??= now;
        return now - _awaySince.Value >= Grace;
    }

    public void Reset() => _awaySince = null;
}

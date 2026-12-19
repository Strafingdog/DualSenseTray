namespace DualSenseTray.Core.Platform;

/// <summary>Lets a repeated message through once, until a different one arrives (keeps the log from filling up).</summary>
public sealed class ChangeFilter
{
    private string? _last;

    public bool IsNew(string message)
    {
        if (message == _last) return false;
        _last = message;
        return true;
    }
}

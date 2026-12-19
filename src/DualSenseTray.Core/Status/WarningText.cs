namespace DualSenseTray.Core.Status;

/// <summary>Copy for the low-battery notifications at 20%, 10% and 5%.</summary>
public static class WarningText
{
    public static (string Title, string Body) For(int threshold, TimeSpan? timeLeft)
    {
        string body = threshold <= 5 ? "Plug it in now."
            : timeLeft is { } t ? $"About {StatusText.Duration(t)} left."
            : "Charge it soon.";
        return ($"DualSense battery at {threshold}%", body);
    }

    public static (string Title, string Body) PsAccessoriesLaunchFailed() =>
        ("Couldn't open PlayStation Accessories", "Windows couldn't start it. Try reinstalling it from Sony's website.");
}

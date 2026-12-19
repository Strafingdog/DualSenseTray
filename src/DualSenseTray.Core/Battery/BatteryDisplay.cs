namespace DualSenseTray.Core.Battery;

/// <summary>The percentage shown to the user. Under = "Under {Percent}%".</summary>
public readonly record struct BatteryDisplay(int Percent, bool Under)
{
    /// <summary>A comparable value: "Under 10%" counts as 9.</summary>
    public int Effective => Under ? Percent - 1 : Percent;

    public string Text => Under ? $"Under {Percent}%" : $"{Percent}%";
}

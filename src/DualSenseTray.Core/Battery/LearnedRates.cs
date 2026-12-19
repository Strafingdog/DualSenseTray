namespace DualSenseTray.Core.Battery;

/// <summary>How long one 10% step takes on this controller, learned from observed steps.</summary>
public sealed record LearnedRates(TimeSpan? DischargeStep, TimeSpan? ChargeStep)
{
    public static LearnedRates None { get; } = new(null, null);
}

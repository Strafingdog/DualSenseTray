using DualSenseTray.Core.Protocol;

namespace DualSenseTray.Core.Battery;

/// <summary>Decides when to warn: once each at 20%, 10% and 5% per discharge, reset by charging.</summary>
public sealed class LowBatteryWarnings
{
    public static readonly int[] Thresholds = { 20, 10, 5 };

    private readonly HashSet<int> _fired;

    /// <param name="alreadyFired">Thresholds announced earlier in this discharge (restored after a restart).</param>
    public LowBatteryWarnings(IEnumerable<int>? alreadyFired = null) => _fired = new HashSet<int>(alreadyFired ?? []);

    /// <summary>Thresholds already announced in the current discharge; persisted so a restart doesn't repeat them.</summary>
    public IReadOnlyCollection<int> Fired => _fired;

    /// <summary>The threshold to announce now, or null. Call on every reading so the state stays current.</summary>
    public int? Check(BatteryDisplay display, ChargeState charge)
    {
        if (charge is ChargeState.Charging or ChargeState.Full)
        {
            _fired.Clear();
            return null;
        }

        int? lowest = null;
        foreach (int t in Thresholds)
            if (!_fired.Contains(t) && display.Effective <= t && (lowest is null || t < lowest)) lowest = t;
        if (lowest is not int hit) return null;

        foreach (int t in Thresholds)
            if (t >= hit) _fired.Add(t);
        return hit;
    }
}

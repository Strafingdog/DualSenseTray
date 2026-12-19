using DualSenseTray.Core.Protocol;

namespace DualSenseTray.Core.Battery;

/// <summary>
/// Turns the controller's 10% levels into 5% steps by learning how long a step takes,
/// and estimates time left / time to full.
/// </summary>
public sealed class BatteryEstimator(LearnedRates initial)
{
    private static readonly TimeSpan Gap = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan MinStep = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan MaxStep = TimeSpan.FromHours(4);
    private const double Keep = 0.7, Blend = 0.3;

    private DateTimeOffset? _stepStart, _lastSeen;
    private bool _interrupted;

    /// <summary>Saved rates outside the plausible 2 min - 4 h per step (e.g. a hand-edited file) are ignored.</summary>
    public LearnedRates Rates { get; private set; } = new(Plausible(initial.DischargeStep), Plausible(initial.ChargeStep));

    private static TimeSpan? Plausible(TimeSpan? step) => step is { } s && s >= MinStep && s <= MaxStep ? s : null;
    public int? Level { get; private set; }
    public ChargeState? Charge { get; private set; }

    /// <summary>Records a reading. Returns true when <see cref="Rates"/> changed.</summary>
    public bool Observe(int level, ChargeState charge, DateTimeOffset now)
    {
        bool changed = false;
        // A step only counts as watched if the previous reading was recent and nothing interrupted since.
        bool continuous = !_interrupted && _lastSeen is { } seen && now - seen <= Gap;
        if (!continuous) _stepStart = null;

        int direction = DirectionOf(charge);
        if (Level is int prev && Charge is { } prevCharge)
        {
            if (direction != DirectionOf(prevCharge))
            {
                _stepStart = null;
            }
            else if (continuous && direction != 0 && level == prev - direction)
            {
                // One level against the direction of travel is noise (a sagging voltage recovering, say):
                // keep the lower reading and the step timer as they were.
                _lastSeen = now;
                _interrupted = false;
                return false;
            }
            else if (direction != 0 && level == prev + direction)
            {
                if (continuous && _stepStart is { } start)
                    changed = Learn(direction, now - start);
                _stepStart = continuous ? now : null;
            }
            else if (level != prev)
            {
                _stepStart = null;
            }
        }

        Level = level;
        Charge = charge;
        _lastSeen = now;
        _interrupted = false;
        return changed;
    }

    public void Disconnected()
    {
        _stepStart = null;
        _interrupted = true;
    }

    public BatteryDisplay Display(DateTimeOffset now)
    {
        if (Level is not int level || Charge is not { } charge) return new BatteryDisplay(0, false);
        if (charge == ChargeState.Full || level >= 10) return new BatteryDisplay(100, false);

        int direction = DirectionOf(charge);
        var rate = RateFor(direction);
        bool known = _stepStart is not null && rate is not null;
        bool upperHalf = false;
        if (known)
        {
            var elapsed = now - _stepStart!.Value;
            var half = rate!.Value / 2;
            upperHalf = direction > 0 ? elapsed >= half : elapsed < half;
        }

        if (level == 0)
            return upperHalf ? new BatteryDisplay(5, false) : new BatteryDisplay(known ? 5 : 10, true);
        return new BatteryDisplay(level * 10 + (upperHalf ? 5 : 0), false);
    }

    public TimeSpan? TimeLeft(DateTimeOffset now)
    {
        if (Charge != ChargeState.Discharging || Level is not int level || Rates.DischargeStep is not { } r) return null;
        return InStep(r, now) + r * level;
    }

    public TimeSpan? TimeToFull(DateTimeOffset now)
    {
        if (Charge != ChargeState.Charging || Level is not int level || Rates.ChargeStep is not { } r) return null;
        if (level >= 10) return TimeSpan.Zero;
        return InStep(r, now) + r * (9 - level);
    }

    private TimeSpan InStep(TimeSpan rate, DateTimeOffset now)
    {
        if (_stepStart is not { } start) return rate / 2;
        var left = rate - (now - start);
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    private bool Learn(int direction, TimeSpan step)
    {
        if (step < MinStep || step > MaxStep) return false;
        var old = RateFor(direction);
        var blended = old is { } o ? o * Keep + step * Blend : step;
        Rates = direction < 0 ? Rates with { DischargeStep = blended } : Rates with { ChargeStep = blended };
        return true;
    }

    private TimeSpan? RateFor(int direction) =>
        direction < 0 ? Rates.DischargeStep : direction > 0 ? Rates.ChargeStep : null;

    /// <summary>-1 discharging (level goes down), +1 charging (up), 0 full or fault.</summary>
    private static int DirectionOf(ChargeState c) => c switch
    {
        ChargeState.Discharging => -1,
        ChargeState.Charging => 1,
        _ => 0,
    };
}

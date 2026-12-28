namespace AutoFlicker.Core;

/// <summary>Turns clicks-per-second, jitter and the interval guarantee into real delays.</summary>
public static class IntervalEngine
{
    /// <summary>Interval in ms without jitter, derived from clicks per second.</summary>
    public static double BaseIntervalMs(FlickerOptions options)
    {
        var cps = Math.Clamp(options.ClicksPerSecond, FlickerOptions.MinCps, FlickerOptions.MaxCps);
        return 1000.0 / cps;
    }

    /// <summary>
    /// Delay before the next click in milliseconds.
    /// Applies the random deviation, then the "at least one click every N ms" cap.
    /// Never returns less than 1 ms.
    /// </summary>
    public static double NextIntervalMs(FlickerOptions options, Random rng)
    {
        var interval = BaseIntervalMs(options);

        var jitter = Math.Clamp(options.JitterPercent, 0, 95) / 100.0;
        if (jitter > 0)
        {
            // Uniform between (1 - jitter) and (1 + jitter).
            interval *= 1 + (rng.NextDouble() * 2 - 1) * jitter;
        }

        if (options.UseMinIntervalGuarantee && options.MinIntervalGuaranteeMs > 0)
        {
            interval = Math.Min(interval, options.MinIntervalGuaranteeMs);
        }

        return Math.Max(1, interval);
    }

    /// <summary>Smallest and largest possible delay for the current options.</summary>
    public static (double Min, double Max) IntervalRangeMs(FlickerOptions options)
    {
        var interval = BaseIntervalMs(options);
        var jitter = Math.Clamp(options.JitterPercent, 0, 95) / 100.0;
        var min = Math.Max(1, interval * (1 - jitter));
        var max = Math.Max(1, interval * (1 + jitter));
        if (options.UseMinIntervalGuarantee && options.MinIntervalGuaranteeMs > 0)
        {
            min = Math.Max(1, Math.Min(min, options.MinIntervalGuaranteeMs));
            max = Math.Max(1, Math.Min(max, options.MinIntervalGuaranteeMs));
        }

        return (min, max);
    }

    /// <summary>How long the button stays down. Always shorter than the interval so clicks stay separate.</summary>
    public static int EffectiveHoldMs(FlickerOptions options, double intervalMs)
    {
        var hold = Math.Max(0, options.HoldDurationMs);
        var ceiling = Math.Max(1, (int)Math.Floor(intervalMs * 0.8));
        return Math.Min(hold, ceiling);
    }

    /// <summary>Random click position inside a square around the centre, clamped to the desktop.</summary>
    public static (int X, int Y) RandomPosition(FlickerOptions options, Random rng, int screenWidth, int screenHeight)
    {
        var radius = Math.Max(0, options.RandomRadiusPx);
        var dx = radius == 0 ? 0 : rng.Next(-radius, radius + 1);
        var dy = radius == 0 ? 0 : rng.Next(-radius, radius + 1);
        var x = options.PositionX + dx;
        var y = options.PositionY + dy;
        if (screenWidth > 0) x = Math.Clamp(x, 0, screenWidth - 1);
        if (screenHeight > 0) y = Math.Clamp(y, 0, screenHeight - 1);
        return (x, y);
    }
}

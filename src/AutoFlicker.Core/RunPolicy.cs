using System.Globalization;

namespace AutoFlicker.Core;

/// <summary>Decides when a run is finished: click limit, duration limit and start delay.</summary>
public static class RunPolicy
{
    /// <summary>True while the run may continue clicking.</summary>
    public static bool ShouldContinue(FlickerOptions options, int clicksDone, TimeSpan activeElapsed)
    {
        if (!options.UnlimitedClicks && clicksDone >= Math.Max(1, options.MaxClicks))
            return false;
        if (options.UseDurationLimit && activeElapsed.TotalMilliseconds >= options.DurationMs)
            return false;
        return true;
    }

    /// <summary>Remaining active time of a run, or null when there is no duration limit.</summary>
    public static TimeSpan? Remaining(FlickerOptions options, TimeSpan activeElapsed)
    {
        if (!options.UseDurationLimit) return null;
        var left = TimeSpan.FromMilliseconds(options.DurationMs) - activeElapsed;
        return left < TimeSpan.Zero ? TimeSpan.Zero : left;
    }

    /// <summary>Progress 0..1 of the run (click limit or duration limit, whichever is closer).</summary>
    public static double Progress(FlickerOptions options, int clicksDone, TimeSpan activeElapsed)
    {
        var progress = 0.0;
        if (!options.UnlimitedClicks)
            progress = Math.Max(progress, (double)clicksDone / Math.Max(1, options.MaxClicks));
        if (options.UseDurationLimit && options.DurationMs > 0)
            progress = Math.Max(progress, activeElapsed.TotalMilliseconds / options.DurationMs);
        return Math.Clamp(progress, 0, 1);
    }

    /// <summary>Formats a duration as h:mm:ss or mm:ss.</summary>
    public static string FormatDuration(TimeSpan time)
    {
        if (time < TimeSpan.Zero) time = TimeSpan.Zero;
        var totalHours = (int)time.TotalHours;
        return totalHours > 0
            ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", totalHours, time.Minutes, time.Seconds)
            : string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", time.Minutes, time.Seconds);
    }

    /// <summary>German-style number with up to two decimals, without trailing zeros.</summary>
    public static string FormatNumber(double value)
    {
        var rounded = Math.Round(value, 2);
        return rounded == Math.Floor(rounded)
            ? ((long)rounded).ToString(CultureInfo.InvariantCulture)
            : rounded.ToString("0.##", CultureInfo.InvariantCulture);
    }
}

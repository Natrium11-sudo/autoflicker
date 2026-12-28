namespace AutoFlicker.Core;

/// <summary>All settings that describe how the flicker clicks.</summary>
public sealed class FlickerOptions
{
    public const double MinCps = 0.1;
    public const double MaxCps = 1000;
    public const int MaxClicksLimit = 1_000_000;
    public const int MaxDurationMsLimit = 24 * 60 * 60 * 1000;

    public MouseButtonKind Button { get; set; } = MouseButtonKind.Left;
    public ClickKind ClickType { get; set; } = ClickKind.Single;
    public FlickerMode Mode { get; set; } = FlickerMode.Single;

    /// <summary>Clicks per second. In Turbo mode the upper limit is 1000 (1 ms).</summary>
    public double ClicksPerSecond { get; set; } = 10;

    /// <summary>How long the mouse button stays pressed, in milliseconds.</summary>
    public int HoldDurationMs { get; set; } = 20;

    public bool UnlimitedClicks { get; set; } = true;
    public int MaxClicks { get; set; } = 100;

    public bool UseFixedPosition { get; set; }
    public int PositionX { get; set; }
    public int PositionY { get; set; }

    /// <summary>Random mode: randomise the click position around a centre.</summary>
    public bool RandomizePosition { get; set; }
    public int RandomRadiusPx { get; set; } = 40;

    /// <summary>Random mode / Pro: random deviation of the interval in percent (0..95).</summary>
    public double JitterPercent { get; set; }

    /// <summary>Guarantee: at least one click every N ms. Caps the interval.</summary>
    public bool UseMinIntervalGuarantee { get; set; }
    public int MinIntervalGuaranteeMs { get; set; } = 100;

    /// <summary>Wait this long after pressing start before the first click.</summary>
    public int StartDelayMs { get; set; }

    /// <summary>Stop automatically after this long.</summary>
    public bool UseDurationLimit { get; set; }
    public int DurationMs { get; set; } = 10_000;

    /// <summary>Hold mode: hold the button until stop instead of releasing after HoldDurationMs.</summary>
    public bool HoldUntilStop { get; set; }

    /// <summary>Sequence mode: start again at step one after the last step.</summary>
    public bool SequenceLoop { get; set; } = true;

    /// <summary>Creates a deep copy.</summary>
    public FlickerOptions Clone() => (FlickerOptions)MemberwiseClone();

    /// <summary>Clamps all values into valid ranges. Call before running.</summary>
    public void Normalize()
    {
        var maxCps = Mode == FlickerMode.Turbo ? MaxCps : MaxCps;
        ClicksPerSecond = Math.Clamp(double.IsFinite(ClicksPerSecond) ? ClicksPerSecond : 10, MinCps, maxCps);
        HoldDurationMs = Math.Clamp(HoldDurationMs, 0, 5000);
        MaxClicks = Math.Clamp(MaxClicks, 1, MaxClicksLimit);
        StartDelayMs = Math.Clamp(StartDelayMs, 0, 60_000);
        DurationMs = Math.Clamp(DurationMs, 100, MaxDurationMsLimit);
        JitterPercent = Math.Clamp(double.IsFinite(JitterPercent) ? JitterPercent : 0, 0, 95);
        MinIntervalGuaranteeMs = Math.Clamp(MinIntervalGuaranteeMs, 1, 60_000);
        RandomRadiusPx = Math.Clamp(RandomRadiusPx, 0, 2000);
        PositionX = Math.Clamp(PositionX, -32_000, 32_000);
        PositionY = Math.Clamp(PositionY, -32_000, 32_000);
        if (Mode != FlickerMode.Toggle)
        {
            // Toggle mode is the only mode that uses the ToggleMode behaviour.
        }
    }

    /// <summary>True when this mode changes the button state in a special way.</summary>
    public bool IsHoldMode => Mode == FlickerMode.Hold;
}

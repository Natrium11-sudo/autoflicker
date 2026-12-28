using AutoFlicker.Core;

namespace AutoFlicker.Tests;

public class IntervalEngineTests
{
    [Theory]
    [InlineData(1, 1000)]
    [InlineData(10, 100)]
    [InlineData(20, 50)]
    [InlineData(100, 10)]
    [InlineData(1000, 1)]
    public void BaseInterval_IsDerivedFromClicksPerSecond(double cps, double expectedMs)
    {
        var options = new FlickerOptions { ClicksPerSecond = cps };
        Assert.Equal(expectedMs, IntervalEngine.BaseIntervalMs(options), 3);
    }

    [Fact]
    public void ClicksPerSecond_IsClamped()
    {
        var tooFast = new FlickerOptions { ClicksPerSecond = 5000 };
        Assert.Equal(1, IntervalEngine.BaseIntervalMs(tooFast), 3);

        var tooSlow = new FlickerOptions { ClicksPerSecond = 0 };
        Assert.Equal(10000, IntervalEngine.BaseIntervalMs(tooSlow), 1);
    }

    [Fact]
    public void NextInterval_WithoutJitter_IsStable()
    {
        var options = new FlickerOptions { ClicksPerSecond = 10 };
        var rng = new Random(7);
        for (var i = 0; i < 50; i++)
            Assert.Equal(100, IntervalEngine.NextIntervalMs(options, rng), 6);
    }

    [Fact]
    public void NextInterval_WithJitter_StaysInRange()
    {
        var options = new FlickerOptions { ClicksPerSecond = 10, JitterPercent = 30 };
        var rng = new Random(1);
        for (var i = 0; i < 1000; i++)
        {
            var interval = IntervalEngine.NextIntervalMs(options, rng);
            Assert.InRange(interval, 70, 130);
        }
    }

    [Fact]
    public void MinimumRateGuarantee_CapsLongIntervals()
    {
        var options = new FlickerOptions
        {
            ClicksPerSecond = 2,
            UseMinIntervalGuarantee = true,
            MinIntervalGuaranteeMs = 100,
        };

        var interval = IntervalEngine.NextIntervalMs(options, new Random(3));
        Assert.Equal(100, interval, 6);
    }

    [Fact]
    public void MinimumRateGuarantee_DoesNotSlowFastClicks()
    {
        var options = new FlickerOptions
        {
            ClicksPerSecond = 50,
            UseMinIntervalGuarantee = true,
            MinIntervalGuaranteeMs = 500,
        };

        Assert.Equal(20, IntervalEngine.NextIntervalMs(options, new Random(3)), 6);
    }

    [Fact]
    public void IntervalRange_RespectsJitterAndGuarantee()
    {
        var options = new FlickerOptions
        {
            ClicksPerSecond = 10,
            JitterPercent = 50,
            UseMinIntervalGuarantee = true,
            MinIntervalGuaranteeMs = 80,
        };

        var (min, max) = IntervalEngine.IntervalRangeMs(options);
        Assert.True(min <= max);
        Assert.Equal(50, min, 6);
        Assert.Equal(80, max, 6);
    }

    [Fact]
    public void NextInterval_IsNeverZero()
    {
        var options = new FlickerOptions { ClicksPerSecond = 1000, JitterPercent = 95 };
        var rng = new Random(11);
        for (var i = 0; i < 500; i++)
            Assert.True(IntervalEngine.NextIntervalMs(options, rng) >= 1);
    }

    [Theory]
    [InlineData(20, 100, 20)]
    [InlineData(0, 100, 0)]
    [InlineData(500, 100, 80)]
    [InlineData(-5, 100, 0)]
    public void EffectiveHold_NeverBlocksTheNextClick(int hold, double interval, int expected)
    {
        var options = new FlickerOptions { HoldDurationMs = hold };
        Assert.Equal(expected, IntervalEngine.EffectiveHoldMs(options, interval));
    }

    [Fact]
    public void RandomPosition_StaysInsideRadiusAndScreen()
    {
        var options = new FlickerOptions { PositionX = 100, PositionY = 200, RandomRadiusPx = 20 };
        var rng = new Random(5);
        for (var i = 0; i < 200; i++)
        {
            var (x, y) = IntervalEngine.RandomPosition(options, rng, 1920, 1080);
            Assert.InRange(x, 80, 120);
            Assert.InRange(y, 180, 220);
        }
    }

    [Fact]
    public void RandomPosition_IsClampedToTheScreen()
    {
        var options = new FlickerOptions { PositionX = 5, PositionY = 1075, RandomRadiusPx = 50 };
        var (x, y) = IntervalEngine.RandomPosition(options, new Random(2), 1920, 1080);
        Assert.InRange(x, 0, 1919);
        Assert.InRange(y, 0, 1079);
    }

    [Fact]
    public void Normalize_FixesBrokenValues()
    {
        var options = new FlickerOptions
        {
            ClicksPerSecond = double.NaN,
            HoldDurationMs = -50,
            MaxClicks = 0,
            JitterPercent = 400,
            DurationMs = 5,
            StartDelayMs = -10,
            RandomRadiusPx = -1,
        };

        options.Normalize();

        Assert.Equal(10, options.ClicksPerSecond);
        Assert.Equal(0, options.HoldDurationMs);
        Assert.Equal(1, options.MaxClicks);
        Assert.Equal(95, options.JitterPercent);
        Assert.Equal(100, options.DurationMs);
        Assert.Equal(0, options.StartDelayMs);
        Assert.Equal(0, options.RandomRadiusPx);
    }
}

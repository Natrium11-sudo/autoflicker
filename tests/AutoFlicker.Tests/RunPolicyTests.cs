using AutoFlicker.Core;

namespace AutoFlicker.Tests;

public class RunPolicyTests
{
    [Fact]
    public void UnlimitedClicks_RunsForever()
    {
        var options = new FlickerOptions { UnlimitedClicks = true };
        Assert.True(RunPolicy.ShouldContinue(options, 100_000, TimeSpan.FromHours(2)));
    }

    [Fact]
    public void ClickLimit_StopsTheRun()
    {
        var options = new FlickerOptions { UnlimitedClicks = false, MaxClicks = 3 };
        Assert.True(RunPolicy.ShouldContinue(options, 0, TimeSpan.Zero));
        Assert.True(RunPolicy.ShouldContinue(options, 2, TimeSpan.Zero));
        Assert.False(RunPolicy.ShouldContinue(options, 3, TimeSpan.Zero));
    }

    [Fact]
    public void DurationLimit_StopsTheRun()
    {
        var options = new FlickerOptions { UseDurationLimit = true, DurationMs = 1000 };
        Assert.True(RunPolicy.ShouldContinue(options, 0, TimeSpan.FromMilliseconds(999)));
        Assert.False(RunPolicy.ShouldContinue(options, 0, TimeSpan.FromMilliseconds(1000)));
    }

    [Fact]
    public void Remaining_ReturnsNullWithoutDurationLimit()
    {
        Assert.Null(RunPolicy.Remaining(new FlickerOptions(), TimeSpan.Zero));
    }

    [Fact]
    public void Remaining_CountsDownAndNeverGoesNegative()
    {
        var options = new FlickerOptions { UseDurationLimit = true, DurationMs = 5000 };
        Assert.Equal(TimeSpan.FromSeconds(3), RunPolicy.Remaining(options, TimeSpan.FromSeconds(2)));
        Assert.Equal(TimeSpan.Zero, RunPolicy.Remaining(options, TimeSpan.FromSeconds(9)));
    }

    [Fact]
    public void Progress_UsesTheCloserLimit()
    {
        var byClicks = new FlickerOptions { UnlimitedClicks = false, MaxClicks = 10 };
        Assert.Equal(0.5, RunPolicy.Progress(byClicks, 5, TimeSpan.Zero), 6);

        var byTime = new FlickerOptions { UseDurationLimit = true, DurationMs = 1000 };
        Assert.Equal(0.25, RunPolicy.Progress(byTime, 3, TimeSpan.FromMilliseconds(250)), 6);

        var noLimit = new FlickerOptions();
        Assert.Equal(0, RunPolicy.Progress(noLimit, 3, TimeSpan.FromSeconds(1)), 6);
    }

    [Theory]
    [InlineData(0, "00:00")]
    [InlineData(9, "00:09")]
    [InlineData(65, "01:05")]
    [InlineData(3661, "1:01:01")]
    [InlineData(-5, "00:00")]
    public void FormatDuration_IsReadable(int seconds, string expected)
    {
        Assert.Equal(expected, RunPolicy.FormatDuration(TimeSpan.FromSeconds(seconds)));
    }

    [Theory]
    [InlineData(10.0, "10")]
    [InlineData(12.5, "12.5")]
    [InlineData(12.346, "12.35")]
    [InlineData(0.5, "0.5")]
    public void FormatNumber_DropsTrailingZeros(double value, string expected)
    {
        Assert.Equal(expected, RunPolicy.FormatNumber(value));
    }
}

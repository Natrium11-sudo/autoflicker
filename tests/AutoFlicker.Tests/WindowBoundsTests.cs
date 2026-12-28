using AutoFlicker.Core;

namespace AutoFlicker.Tests;

public class WindowBoundsTests
{
    private static readonly ScreenArea WorkArea = new(0, 0, 1920, 1080);

    [Theory]
    [InlineData(-4000.0, 8000.0)]
    [InlineData(3000.0, 100.0)]
    [InlineData(100.0, 2000.0)]
    [InlineData(-150.0, -90.0)]
    public void WindowOutsideTheWorkArea_IsCentred(double left, double top)
    {
        var bounds = WindowPlacement.Fit(left, top, 1220, 820, WorkArea);

        Assert.Equal(350, bounds.Left, 3);
        Assert.Equal(130, bounds.Top, 3);
        Assert.Equal(1220, bounds.Width, 3);
        Assert.Equal(820, bounds.Height, 3);
    }

    [Fact]
    public void WindowPartlyOutsideTheWorkArea_IsCentred()
    {
        var bounds = WindowPlacement.Fit(1500, 500, 1220, 820, WorkArea);

        Assert.Equal(350, bounds.Left, 3);
        Assert.Equal(130, bounds.Top, 3);
    }

    [Fact]
    public void WindowInsideTheWorkArea_KeepsItsPosition()
    {
        var bounds = WindowPlacement.Fit(120, 80, 1220, 820, WorkArea);

        Assert.Equal(120, bounds.Left, 3);
        Assert.Equal(80, bounds.Top, 3);
        Assert.Equal(1220, bounds.Width, 3);
        Assert.Equal(820, bounds.Height, 3);
    }

    [Fact]
    public void MissingOrZeroSize_UsesDefaultAndMinimumSize()
    {
        var bounds = WindowPlacement.Fit(null, null, 0, 0, WorkArea);
        Assert.Equal(1220, bounds.Width, 3);
        Assert.Equal(820, bounds.Height, 3);

        var small = WindowPlacement.Fit(null, null, 200, 200, WorkArea);
        Assert.Equal(WindowPlacement.MinWidth, small.Width, 3);
        Assert.Equal(WindowPlacement.MinHeight, small.Height, 3);
    }

    [Fact]
    public void WindowLargerThanTheWorkArea_IsShrunkToFit()
    {
        var bounds = WindowPlacement.Fit(0, 0, 4000, 3000, WorkArea);

        Assert.Equal(0, bounds.Left, 3);
        Assert.Equal(0, bounds.Top, 3);
        Assert.Equal(1920, bounds.Width, 3);
        Assert.Equal(1080, bounds.Height, 3);
    }

    [Fact]
    public void NonFiniteWindowBounds_AreNotWrittenAsJson()
    {
        var settings = new AppSettings
        {
            WindowLeft = double.NaN,
            WindowTop = double.PositiveInfinity,
            WindowWidth = double.NegativeInfinity,
            WindowHeight = double.NaN,
        };

        var json = SettingsSerializer.ToJson(settings);
        var loaded = SettingsSerializer.FromJson(json);

        Assert.NotNull(loaded);
        Assert.Null(loaded!.WindowLeft);
        Assert.Null(loaded.WindowTop);
        Assert.Equal(0, loaded.WindowWidth);
        Assert.Equal(0, loaded.WindowHeight);
    }

    [Fact]
    public void InvalidWindowPlacementValues_FallBackToDefaults()
    {
        var bounds = WindowPlacement.Fit(double.NaN, double.PositiveInfinity, double.NaN, double.NegativeInfinity, WorkArea);

        Assert.Equal(350, bounds.Left, 3);
        Assert.Equal(130, bounds.Top, 3);
        Assert.Equal(1220, bounds.Width, 3);
        Assert.Equal(820, bounds.Height, 3);
    }

    [Fact]
    public void ZeroAndTooLargeSizes_AreRepaired()
    {
        var zero = WindowPlacement.Fit(0, 0, 0, 0, WorkArea);
        Assert.Equal(1220, zero.Width, 3);
        Assert.Equal(820, zero.Height, 3);

        var huge = WindowPlacement.Fit(0, 0, 100000, 100000, WorkArea);
        Assert.Equal(1920, huge.Width, 3);
        Assert.Equal(1080, huge.Height, 3);
    }

    [Fact]
    public void UnusableWorkArea_ReturnsDefaults()
    {
        var bounds = WindowPlacement.Fit(10, 10, 100, 100, new ScreenArea(double.NaN, 0, 1920, 1080));
        Assert.Equal(0, bounds.Left, 3);
        Assert.Equal(0, bounds.Top, 3);
        Assert.Equal(WindowPlacement.DefaultWidth, bounds.Width, 3);
        Assert.Equal(WindowPlacement.DefaultHeight, bounds.Height, 3);
    }

    [Fact]
    public void FiniteWindowBounds_SurviveTheRoundTrip()
    {
        var settings = new AppSettings { WindowLeft = 120, WindowTop = 80, WindowWidth = 1220, WindowHeight = 820 };

        var loaded = SettingsSerializer.FromJson(SettingsSerializer.ToJson(settings));

        Assert.NotNull(loaded);
        Assert.Equal(120, loaded!.WindowLeft);
        Assert.Equal(80, loaded.WindowTop);
        Assert.Equal(1220, loaded.WindowWidth);
        Assert.Equal(820, loaded.WindowHeight);
    }
}

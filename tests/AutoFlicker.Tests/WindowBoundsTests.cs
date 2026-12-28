using AutoFlicker.Core;

namespace AutoFlicker.Tests;

public class WindowBoundsTests
{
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

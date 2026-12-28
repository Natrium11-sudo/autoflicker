using AutoFlicker.Core;

namespace AutoFlicker.Tests;

public class ThemeCatalogTests
{
    [Fact]
    public void ThereAreAtLeastTenThemes()
    {
        Assert.True(ThemeCatalog.All.Count >= 10, $"Only {ThemeCatalog.All.Count} themes");
    }

    [Fact]
    public void ThemeIdsAreUnique()
    {
        var ids = ThemeCatalog.All.Select(t => t.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void EveryThemeHasValidColors()
    {
        foreach (var theme in ThemeCatalog.All)
        {
            foreach (var color in Colors(theme))
            {
                Assert.True(ThemeCatalog.IsHexColor(color), $"{theme.Id}: '{color}' is not a colour");
            }
        }
    }

    [Fact]
    public void EveryThemeHasReadableText()
    {
        foreach (var theme in ThemeCatalog.All)
        {
            Assert.True(ThemeCatalog.Contrast(theme.Text, theme.Background) >= 7,
                $"{theme.Id}: text on background has low contrast");
            Assert.True(ThemeCatalog.Contrast(theme.Text, theme.Surface) >= 7,
                $"{theme.Id}: text on surface has low contrast");
        }
    }

    [Fact]
    public void MutedTextIsStillReadable()
    {
        foreach (var theme in ThemeCatalog.All)
        {
            Assert.True(ThemeCatalog.Contrast(theme.Muted, theme.Background) >= 3.5,
                $"{theme.Id}: muted text is too weak");
        }
    }

    [Fact]
    public void ButtonsHaveReadableLabels()
    {
        foreach (var theme in ThemeCatalog.All)
        {
            Assert.True(ThemeCatalog.Contrast(theme.AccentText, theme.Accent) >= 4.5,
                $"{theme.Id}: accent button text is too weak");
        }
    }

    [Fact]
    public void AccentStandsOutFromTheBackground()
    {
        foreach (var theme in ThemeCatalog.All)
        {
            Assert.True(ThemeCatalog.Contrast(theme.Accent, theme.Background) >= 3,
                $"{theme.Id}: accent does not stand out");
        }
    }

    [Fact]
    public void ThereAreLightAndDarkThemes()
    {
        Assert.Contains(ThemeCatalog.All, t => t.IsDark);
        Assert.Contains(ThemeCatalog.All, t => !t.IsDark);
    }

    [Fact]
    public void UnknownThemeFallsBackToTheDefault()
    {
        Assert.Equal(ThemeCatalog.Default.Id, ThemeCatalog.GetById("does-not-exist").Id);
        Assert.Equal("neon", ThemeCatalog.GetById("NEON").Id);
        Assert.Equal("neon", ThemeCatalog.GetById("neon").Id);
    }

    [Fact]
    public void ThemesHaveNamesInBothLanguages()
    {
        foreach (var theme in ThemeCatalog.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(theme.NameDe));
            Assert.False(string.IsNullOrWhiteSpace(theme.NameEn));
            Assert.Equal(theme.NameEn, theme.Name("en"));
            Assert.Equal(theme.NameDe, theme.Name("de"));
        }
    }

    [Fact]
    public void ContrastRatio_MatchesKnownValues()
    {
        Assert.Equal(21, ThemeCatalog.Contrast("#000000", "#FFFFFF"), 3);
        Assert.Equal(1, ThemeCatalog.Contrast("#FFFFFF", "#FFFFFF"), 3);
    }

    private static IEnumerable<string> Colors(ThemeDefinition t) => new[]
    {
        t.Background, t.Surface, t.SurfaceAlt, t.Border, t.Text, t.Muted, t.Accent, t.AccentAlt, t.AccentText, t.Success, t.Danger,
    };
}

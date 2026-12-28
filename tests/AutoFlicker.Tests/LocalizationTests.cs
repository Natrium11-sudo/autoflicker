using AutoFlicker.Core;

namespace AutoFlicker.Tests;

public class LocalizationTests
{
    [Fact]
    public void EveryKeyExistsInBothLanguages()
    {
        Assert.NotEmpty(Localization.Keys);
        foreach (var key in Localization.Keys)
        {
            Assert.False(string.IsNullOrWhiteSpace(Localization.Get("de", key)));
            Assert.False(string.IsNullOrWhiteSpace(Localization.Get("en", key)));
            Assert.NotEqual(key, Localization.Get("de", key));
            Assert.NotEqual(key, Localization.Get("en", key));
        }
    }

    [Fact]
    public void UnknownKeyReturnsTheKey()
    {
        Assert.Equal("gibt.es.nicht", Localization.Get("de", "gibt.es.nicht"));
    }

    [Fact]
    public void PlaceholdersAreFilled()
    {
        var text = Localization.Get("de", "seq.count", 3);
        Assert.Contains("3", text);
        Assert.DoesNotContain("{0}", text);

        var english = Localization.Get("en", "pos.captured", 120, 450);
        Assert.Contains("120", english);
        Assert.Contains("450", english);
    }

    [Fact]
    public void BrokenPlaceholdersDoNotThrow()
    {
        Assert.NotNull(Localization.Get("de", "btn.start", "extra"));
    }

    [Fact]
    public void GermanAndEnglishDifferForCoreLabels()
    {
        Assert.Equal("Start", Localization.Get("de", "btn.start"));
        Assert.Equal("Start", Localization.Get("en", "btn.start"));
        Assert.Equal("Stopp", Localization.Get("de", "btn.stop"));
        Assert.Equal("Stop", Localization.Get("en", "btn.stop"));
    }
}

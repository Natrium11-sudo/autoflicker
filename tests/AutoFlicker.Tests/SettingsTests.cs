using AutoFlicker.Core;

namespace AutoFlicker.Tests;

public class SettingsTests
{
    [Fact]
    public void Settings_RoundTripKeepsAllValues()
    {
        var settings = new AppSettings
        {
            ThemeId = "neon",
            Language = "en",
            HotkeyStart = "Ctrl+F6",
            HotkeyEmergency = "F8",
            TrayEnabled = false,
            TopMost = true,
            CustomAccent = "#FF6AD5",
            Options = new FlickerOptions
            {
                Mode = FlickerMode.Random,
                Button = MouseButtonKind.Right,
                ClickType = ClickKind.Double,
                ClicksPerSecond = 42.5,
                HoldDurationMs = 12,
                UnlimitedClicks = false,
                MaxClicks = 777,
                UseFixedPosition = true,
                PositionX = 640,
                PositionY = 360,
                JitterPercent = 25,
                UseMinIntervalGuarantee = true,
                MinIntervalGuaranteeMs = 250,
                StartDelayMs = 900,
                UseDurationLimit = true,
                DurationMs = 12_000,
                RandomizePosition = true,
                RandomRadiusPx = 33,
            },
            Sequence = new List<SequenceStep>
            {
                new() { X = 1, Y = 2, DelayAfterMs = 55, Button = MouseButtonKind.Middle, ClickType = ClickKind.Double },
            },
            Profiles = new List<Profile>
            {
                new() { Name = "Minecraft", Options = new FlickerOptions { ClicksPerSecond = 7 } },
            },
        };

        var loaded = SettingsSerializer.FromJson(SettingsSerializer.ToJson(settings));

        Assert.NotNull(loaded);
        Assert.Equal("neon", loaded!.ThemeId);
        Assert.Equal("en", loaded.Language);
        Assert.Equal("Ctrl+F6", loaded.HotkeyStart);
        Assert.False(loaded.TrayEnabled);
        Assert.True(loaded.TopMost);
        Assert.Equal("#FF6AD5", loaded.CustomAccent);
        Assert.Equal(FlickerMode.Random, loaded.Options.Mode);
        Assert.Equal(MouseButtonKind.Right, loaded.Options.Button);
        Assert.Equal(ClickKind.Double, loaded.Options.ClickType);
        Assert.Equal(42.5, loaded.Options.ClicksPerSecond, 6);
        Assert.Equal(12, loaded.Options.HoldDurationMs);
        Assert.False(loaded.Options.UnlimitedClicks);
        Assert.Equal(777, loaded.Options.MaxClicks);
        Assert.Equal(640, loaded.Options.PositionX);
        Assert.Equal(360, loaded.Options.PositionY);
        Assert.Equal(25, loaded.Options.JitterPercent);
        Assert.True(loaded.Options.UseMinIntervalGuarantee);
        Assert.Equal(250, loaded.Options.MinIntervalGuaranteeMs);
        Assert.Equal(900, loaded.Options.StartDelayMs);
        Assert.True(loaded.Options.UseDurationLimit);
        Assert.Equal(12_000, loaded.Options.DurationMs);
        Assert.True(loaded.Options.RandomizePosition);
        Assert.Equal(33, loaded.Options.RandomRadiusPx);
        Assert.Single(loaded.Sequence);
        Assert.Equal(55, loaded.Sequence[0].DelayAfterMs);
        Assert.Single(loaded.Profiles);
        Assert.Equal("Minecraft", loaded.Profiles[0].Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("\"text\"")]
    public void BrokenSettings_ReturnNull(string? json)
    {
        Assert.Null(SettingsSerializer.FromJson(json));
    }

    [Fact]
    public void Sanitize_RepairsBadValues()
    {
        var broken = new AppSettings
        {
            ThemeId = "nope",
            Language = "fr",
            HotkeyStart = "Nonsense+F6",
            CustomAccent = "red",
            Options = null!,
            Sequence = null!,
            Profiles = null!,
        };

        var fixedSettings = SettingsSerializer.Sanitize(broken);

        Assert.Equal(ThemeCatalog.Default.Id, fixedSettings.ThemeId);
        Assert.Equal("de", fixedSettings.Language);
        Assert.Equal("F6", fixedSettings.HotkeyStart);
        Assert.Equal("", fixedSettings.CustomAccent);
        Assert.NotNull(fixedSettings.Options);
        Assert.NotNull(fixedSettings.Sequence);
        Assert.NotNull(fixedSettings.Profiles);
    }

    [Fact]
    public void ClicksPerSecond_IsClampedWhileLoading()
    {
        var json = "{\"options\":{\"clicksPerSecond\":999999,\"maxClicks\":-20}}";
        var loaded = SettingsSerializer.FromJson(json);
        Assert.NotNull(loaded);
        Assert.Equal(FlickerOptions.MaxCps, loaded!.Options.ClicksPerSecond);
        Assert.Equal(1, loaded.Options.MaxClicks);
    }

    [Fact]
    public void SaveAndLoad_WorkOnDisk()
    {
        var directory = Path.Combine(Path.GetTempPath(), "autoflicker-test-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "settings.json");
        try
        {
            Assert.Equal("midnight", SettingsSerializer.Load(path).ThemeId);

            SettingsSerializer.Save(path, new AppSettings { ThemeId = "matrix" });
            Assert.True(File.Exists(path));
            Assert.Equal("matrix", SettingsSerializer.Load(path).ThemeId);

            SettingsSerializer.Save(path, new AppSettings { ThemeId = "gold" });
            Assert.Equal("gold", SettingsSerializer.Load(path).ThemeId);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void ProfileExportImport_Works()
    {
        var directory = Path.Combine(Path.GetTempPath(), "autoflicker-test-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "profil.json");
        try
        {
            var profile = new Profile
            {
                Name = "Crafting",
                Options = new FlickerOptions { Mode = FlickerMode.Hold, HoldUntilStop = true },
                Sequence = new List<SequenceStep> { new() { X = 10, Y = 20 } },
            };

            SettingsSerializer.ExportProfile(path, profile);
            var imported = SettingsSerializer.ImportProfile(path);

            Assert.NotNull(imported);
            Assert.Equal("Crafting", imported!.Name);
            Assert.Equal(FlickerMode.Hold, imported.Options.Mode);
            Assert.True(imported.Options.HoldUntilStop);
            Assert.Single(imported.Sequence);
            Assert.Equal(10, imported.Sequence[0].X);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void ImportProfile_RejectsInvalidFiles()
    {
        var directory = Path.Combine(Path.GetTempPath(), "autoflicker-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "kaputt.json");
        File.WriteAllText(path, "das ist kein json");
        try
        {
            Assert.Null(SettingsSerializer.ImportProfile(path));
            Assert.Null(SettingsSerializer.ImportProfile(Path.Combine(directory, "fehlt.json")));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void UnknownJsonFieldsAreIgnored()
    {
        var loaded = SettingsSerializer.FromJson("{\"themeId\":\"ocean\",\"somethingNew\":true}");
        Assert.NotNull(loaded);
        Assert.Equal("ocean", loaded!.ThemeId);
    }
}

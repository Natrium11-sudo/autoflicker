using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoFlicker.Core;

/// <summary>A saved set of options plus an optional sequence.</summary>
public sealed class Profile
{
    public string Name { get; set; } = "";
    public FlickerOptions Options { get; set; } = new();
    public List<SequenceStep> Sequence { get; set; } = new();
}

/// <summary>Everything that is stored between starts.</summary>
public sealed class AppSettings
{
    public int Version { get; set; } = 1;
    public FlickerOptions Options { get; set; } = new();
    public string ThemeId { get; set; } = "midnight";
    public string Language { get; set; } = "de";

    public string HotkeyStart { get; set; } = "F6";
    public string HotkeyPause { get; set; } = "F7";
    public string HotkeyEmergency { get; set; } = "F8";

    public bool TrayEnabled { get; set; } = true;
    public bool TopMost { get; set; }

    /// <summary>Own accent colour overriding the theme, e.g. "#FF6AD5". Empty = theme colour.</summary>
    public string CustomAccent { get; set; } = "";

    public List<SequenceStep> Sequence { get; set; } = new();
    public List<Profile> Profiles { get; set; } = new();

    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public double WindowWidth { get; set; }
    public double WindowHeight { get; set; }
}

/// <summary>Reads and writes settings and profiles as JSON.</summary>
public static class SettingsSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public static string ToJson(AppSettings settings) => JsonSerializer.Serialize(Sanitize(settings), Options);

    public static string ToJson(Profile profile) => JsonSerializer.Serialize(profile, Options);

    /// <summary>Parses settings. Returns null for broken input.</summary>
    public static AppSettings? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(json, Options);
            return settings is null ? null : Sanitize(settings);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Parses a profile file. Returns null for broken input.</summary>
    public static Profile? ProfileFromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var profile = JsonSerializer.Deserialize<Profile>(json, Options);
            if (profile is null) return null;
            profile.Options ??= new FlickerOptions();
            profile.Sequence ??= new List<SequenceStep>();
            profile.Name = string.IsNullOrWhiteSpace(profile.Name) ? "Profil" : profile.Name.Trim();
            profile.Options.Normalize();
            return profile;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Fills missing parts and fixes wrong values.</summary>
    public static AppSettings Sanitize(AppSettings? settings)
    {
        settings ??= new AppSettings();
        settings.Options ??= new FlickerOptions();
        settings.Options.Normalize();
        settings.Sequence ??= new List<SequenceStep>();
        settings.Profiles ??= new List<Profile>();
        foreach (var profile in settings.Profiles)
        {
            profile.Options ??= new FlickerOptions();
            profile.Sequence ??= new List<SequenceStep>();
            profile.Options.Normalize();
        }
        if (ThemeCatalog.GetById(settings.ThemeId).Id != settings.ThemeId)
            settings.ThemeId = ThemeCatalog.Default.Id;
        if (settings.Language is not ("de" or "en")) settings.Language = "de";
        if (!ThemeCatalog.IsHexColor(settings.CustomAccent)) settings.CustomAccent = "";
        if (!HotkeyParser.TryParse(settings.HotkeyStart, out _)) settings.HotkeyStart = "F6";
        if (!HotkeyParser.TryParse(settings.HotkeyPause, out _)) settings.HotkeyPause = "F7";
        if (!HotkeyParser.TryParse(settings.HotkeyEmergency, out _)) settings.HotkeyEmergency = "F8";
        if (settings.WindowLeft is not { } left || !double.IsFinite(left)) settings.WindowLeft = null;
        if (settings.WindowTop is not { } top || !double.IsFinite(top)) settings.WindowTop = null;
        if (!double.IsFinite(settings.WindowWidth) || settings.WindowWidth < 0) settings.WindowWidth = 0;
        if (!double.IsFinite(settings.WindowHeight) || settings.WindowHeight < 0) settings.WindowHeight = 0;
        return settings;
    }

    /// <summary>Writes a file safely: temp file first, then replace.</summary>
    public static void SaveFile(string path, string content)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        var temp = path + ".tmp";
        File.WriteAllText(temp, content);
        if (File.Exists(path)) File.Replace(temp, path, null);
        else File.Move(temp, path);
    }

    public static void Save(string path, AppSettings settings) => SaveFile(path, ToJson(settings));

    /// <summary>Loads settings from disk, or returns defaults.</summary>
    public static AppSettings Load(string path)
    {
        try
        {
            return File.Exists(path) ? Sanitize(FromJson(File.ReadAllText(path))) : new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    public static void ExportProfile(string path, Profile profile) => SaveFile(path, ToJson(profile));

    public static Profile? ImportProfile(string path)
    {
        try
        {
            return ProfileFromJson(File.ReadAllText(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

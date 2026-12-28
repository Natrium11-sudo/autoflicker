using AutoFlicker.Core;

namespace AutoFlicker.App.Resources;

/// <summary>Provides the current texts to XAML and refreshes every label on a language switch.</summary>
public sealed class Localizer : System.ComponentModel.INotifyPropertyChanged
{
    public static Localizer Instance { get; } = new();

    private string _language = "de";

    public string Language => _language;

    public string this[string key] => Localization.Get(_language, key);

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public void SetLanguage(string language)
    {
        language = language == "en" ? "en" : "de";
        if (_language == language) return;
        _language = language;
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Language)));
    }
}

/// <summary>Applies a theme or a custom accent colour to the whole window.</summary>
public static class ThemeManager
{
    public static void Apply(ThemeDefinition theme, string? customAccent)
    {
        var accent = ThemeCatalog.IsHexColor(customAccent) ? customAccent! : theme.Accent;
        var accentAlt = theme.AccentAlt;
        var accentText = ThemeCatalog.IsHexColor(customAccent) ? BestTextOn(accent) : theme.AccentText;

        SetColor("BgColor", theme.Background);
        SetColor("SurfaceColor", theme.Surface);
        SetColor("SurfaceAltColor", theme.SurfaceAlt);
        SetColor("BorderColor", theme.Border);
        SetColor("TextColor", theme.Text);
        SetColor("MutedColor", theme.Muted);
        SetColor("AccentColor", accent);
        SetColor("AccentAltColor", accentAlt);
        SetColor("AccentTextColor", accentText);
        SetColor("SuccessColor", theme.Success);
        SetColor("DangerColor", theme.Danger);

        var resources = System.Windows.Application.Current?.Resources;
        if (resources is null) return;
        resources["BgBrush"] = Brush(theme.Background);
        resources["SurfaceBrush"] = Brush(theme.Surface);
        resources["SurfaceAltBrush"] = Brush(theme.SurfaceAlt);
        resources["BorderBrush"] = Brush(theme.Border);
        resources["TextBrush"] = Brush(theme.Text);
        resources["MutedBrush"] = Brush(theme.Muted);
        resources["AccentBrush"] = Brush(accent);
        resources["AccentAltBrush"] = Brush(accentAlt);
        resources["AccentTextBrush"] = Brush(accentText);
        resources["SuccessBrush"] = Brush(theme.Success);
        resources["DangerBrush"] = Brush(theme.Danger);

        // A soft wash of the accent colour for the app background.
        var accentColor = ToColor(accent);
        resources["AmbientBrush"] = new System.Windows.Media.RadialGradientBrush(
            WithAlpha(accentColor, 0x3D),
            System.Windows.Media.Color.FromArgb(0, 0, 0, 0));
    }

    private static System.Windows.Media.Color WithAlpha(System.Windows.Media.Color color, byte alpha)
        => System.Windows.Media.Color.FromArgb(alpha, color.R, color.G, color.B);

    /// <summary>Black or white, whichever reads better on the given colour.</summary>
    public static string BestTextOn(string background)
    {
        var withWhite = ThemeCatalog.Contrast(background, "#FFFFFF");
        var withBlack = ThemeCatalog.Contrast(background, "#0B0B14");
        return withWhite >= withBlack ? "#FFFFFF" : "#0B0B14";
    }

    private static void SetColor(string key, string hex)
    {
        if (System.Windows.Application.Current is { } app)
            app.Resources[key] = ToColor(hex);
    }

    public static System.Windows.Media.Color ToColor(string hex)
    {
        var (r, g, b) = ThemeCatalog.ParseRgb(hex);
        return System.Windows.Media.Color.FromRgb((byte)r, (byte)g, (byte)b);
    }

    private static System.Windows.Media.SolidColorBrush Brush(string hex)
    {
        var brush = new System.Windows.Media.SolidColorBrush(ToColor(hex));
        brush.Freeze();
        return brush;
    }
}

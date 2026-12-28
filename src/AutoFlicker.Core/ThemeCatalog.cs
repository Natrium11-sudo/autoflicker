namespace AutoFlicker.Core;

/// <summary>A colour palette. All colours are "#RRGGBB" strings.</summary>
public sealed record ThemeDefinition(
    string Id,
    string NameDe,
    string NameEn,
    bool IsDark,
    string Background,
    string Surface,
    string SurfaceAlt,
    string Border,
    string Text,
    string Muted,
    string Accent,
    string AccentAlt,
    string AccentText,
    string Success,
    string Danger)
{
    public string Name(string language) => language == "en" ? NameEn : NameDe;
}

/// <summary>All built-in themes.</summary>
public static class ThemeCatalog
{
    public static IReadOnlyList<ThemeDefinition> All { get; } = new List<ThemeDefinition>
    {
        new("midnight", "Mitternacht", "Midnight", true,
            "#0B0E18", "#141A2A", "#1B2336", "#26304A", "#EEF2FF", "#94A0C0", "#8B7BFF", "#5AD1FF", "#0B0E18", "#35D07F", "#FF5A6A"),
        new("neon", "Neon", "Neon", true,
            "#06070F", "#0E1122", "#151A33", "#232B52", "#E9F6FF", "#7C8FB5", "#00E5FF", "#FF3DA5", "#04121A", "#2BFFB0", "#FF5470"),
        new("matrix", "Matrix", "Matrix", true,
            "#04100A", "#0A1D12", "#0F2A1A", "#1D4630", "#DFFFE9", "#74A98B", "#29FF87", "#7CFF4F", "#04100A", "#29FF87", "#FF6B6B"),
        new("gold", "Königsgold", "Royal Gold", true,
            "#0D0B07", "#191510", "#221C14", "#3A2F1D", "#F7ECCE", "#B3A07A", "#F2C14E", "#FFF3B0", "#17120A", "#8BE08A", "#FF6B6B"),
        new("ocean", "Ozean", "Ocean", true,
            "#04141F", "#0A2233", "#0E2C42", "#1B4A66", "#E6F7FF", "#86AFC4", "#2AB8FF", "#35E0C0", "#04141F", "#2BE08E", "#FF6B6B"),
        new("sunset", "Sonnenuntergang", "Sunset", true,
            "#170B18", "#241225", "#2F1930", "#4A2A42", "#FFEDE6", "#C09AA6", "#FF7A4D", "#FFC64B", "#1A0B0C", "#5CE0A0", "#FF5470"),
        new("vaporwave", "Vaporwave", "Vaporwave", true,
            "#150B26", "#201237", "#2A1847", "#43285F", "#FDEBFF", "#B798D8", "#FF6AD5", "#7DF9FF", "#1A0416", "#5CF0B0", "#FF5470"),
        new("forest", "Wald", "Forest", true,
            "#07130E", "#0D2018", "#122B20", "#204633", "#EAFBF0", "#8AB2A0", "#4CE08A", "#D6F56B", "#05130C", "#4CE08A", "#FF7A7A"),
        new("glass", "Glas", "Glass", true,
            "#101522", "#1A2233", "#222C42", "#31405C", "#F1F5FF", "#9DAABF", "#8AB4FF", "#C9D8FF", "#0A0F1A", "#59E0A0", "#FF6B7A"),
        new("daylight", "Tageslicht", "Daylight", false,
            "#F3F5FA", "#FFFFFF", "#E8ECF5", "#D3DAE8", "#101828", "#5A6B85", "#2B5CFF", "#00A6A0", "#FFFFFF", "#0F9D58", "#D93025"),
        new("inferno", "Inferno", "Inferno", true,
            "#120607", "#200D0E", "#2B1315", "#4A1F22", "#FFECEC", "#C0999B", "#FF3B5C", "#FF9F1C", "#12060A", "#5AD99A", "#FF6B6B"),
        new("aurora", "Polarlicht", "Aurora", true,
            "#04121A", "#0A2130", "#0E2C3E", "#1C4557", "#EAFDFF", "#84AEBF", "#3DF5C4", "#8C7BFF", "#03120E", "#3DF5C4", "#FF6B7A"),
    };

    public static ThemeDefinition Default => All[0];

    public static ThemeDefinition GetById(string? id)
        => All.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase)) ?? Default;

    /// <summary>Relative luminance of "#RRGGBB" (WCAG).</summary>
    public static double Luminance(string hex)
    {
        var (r, g, b) = ParseRgb(hex);
        static double Channel(double c)
        {
            c /= 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(r) + 0.7152 * Channel(g) + 0.0722 * Channel(b);
    }

    /// <summary>WCAG contrast ratio between two colours (1..21).</summary>
    public static double Contrast(string first, string second)
    {
        var a = Luminance(first);
        var b = Luminance(second);
        var lighter = Math.Max(a, b);
        var darker = Math.Min(a, b);
        return (lighter + 0.05) / (darker + 0.05);
    }

    public static (int R, int G, int B) ParseRgb(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return (0, 0, 0);
        var text = hex.TrimStart('#');
        if (text.Length == 3)
            text = string.Concat(text[0], text[0], text[1], text[1], text[2], text[2]);
        if (text.Length < 6) return (0, 0, 0);
        return (Convert.ToInt32(text[..2], 16), Convert.ToInt32(text.Substring(2, 2), 16), Convert.ToInt32(text.Substring(4, 2), 16));
    }

    /// <summary>True when the string is a valid "#RRGGBB" colour.</summary>
    public static bool IsHexColor(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return false;
        var text = hex.TrimStart('#');
        if (text.Length == 3) text = string.Concat(text[0], text[0], text[1], text[1], text[2], text[2]);
        return text.Length == 6 && text.All(Uri.IsHexDigit);
    }
}

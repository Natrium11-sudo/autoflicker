namespace AutoFlicker.App.ViewModels;

/// <summary>A theme as shown in the design picker.</summary>
public sealed class ThemeVm
{
    public ThemeVm(string id, string name, string accent, string surface, string background, bool isDark)
    {
        Id = id;
        Name = name;
        Accent = accent;
        Surface = surface;
        Background = background;
        IsDark = isDark;
    }

    public string Id { get; }
    public string Name { get; }
    public string Accent { get; }
    public string Surface { get; }
    public string Background { get; }
    public bool IsDark { get; }
}

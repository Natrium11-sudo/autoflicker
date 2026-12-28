namespace AutoFlicker.Core;

/// <summary>A rectangle on the desktop. All values are in the same unit.</summary>
public readonly record struct ScreenArea(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;
    public double Bottom => Top + Height;

    public bool IsUsable =>
        double.IsFinite(Left) && double.IsFinite(Top) &&
        double.IsFinite(Width) && double.IsFinite(Height) &&
        Width > 0 && Height > 0;
}

/// <summary>Where the main window should appear.</summary>
public readonly record struct WindowBounds(double Left, double Top, double Width, double Height);

/// <summary>
/// Keeps the main window on the visible desktop. A saved position outside the
/// work area is replaced by a centred position. The window is never smaller
/// than its minimum size and never hidden by bad saved values.
/// </summary>
public static class WindowPlacement
{
    public const double DefaultWidth = 1220;
    public const double DefaultHeight = 820;
    public const double MinWidth = 1000;
    public const double MinHeight = 680;

    public static WindowBounds Fit(
        double? left,
        double? top,
        double width,
        double height,
        ScreenArea workArea)
    {
        if (!workArea.IsUsable)
            return new WindowBounds(0, 0, DefaultWidth, DefaultHeight);

        var fittedWidth = FitSize(width, DefaultWidth, MinWidth, workArea.Width);
        var fittedHeight = FitSize(height, DefaultHeight, MinHeight, workArea.Height);

        if (left is { } savedLeft && top is { } savedTop &&
            double.IsFinite(savedLeft) && double.IsFinite(savedTop) &&
            savedLeft >= workArea.Left && savedTop >= workArea.Top &&
            savedLeft + fittedWidth <= workArea.Right &&
            savedTop + fittedHeight <= workArea.Bottom)
        {
            return new WindowBounds(savedLeft, savedTop, fittedWidth, fittedHeight);
        }

        return new WindowBounds(
            workArea.Left + (workArea.Width - fittedWidth) / 2,
            workArea.Top + (workArea.Height - fittedHeight) / 2,
            fittedWidth,
            fittedHeight);
    }

    private static double FitSize(double requested, double fallback, double minimum, double available)
    {
        var size = double.IsFinite(requested) && requested > 0 ? requested : fallback;
        return Math.Min(available, Math.Max(minimum, size));
    }
}

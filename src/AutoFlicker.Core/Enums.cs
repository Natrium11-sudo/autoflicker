namespace AutoFlicker.Core;

/// <summary>Which mouse button the flicker presses.</summary>
public enum MouseButtonKind
{
    Left = 0,
    Right = 1,
    Middle = 2,
}

/// <summary>Single click (down + up) or double click (two quick clicks).</summary>
public enum ClickKind
{
    Single = 0,
    Double = 1,
}

/// <summary>The main modes offered in the sidebar.</summary>
public enum FlickerMode
{
    Single = 0,
    Turbo = 1,
    Random = 2,
    Sequence = 3,
    Hold = 4,
    Toggle = 5,
}

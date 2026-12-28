namespace AutoFlicker.Core;

/// <summary>One click point in a recorded sequence.</summary>
public sealed class SequenceStep
{
    public int X { get; set; }
    public int Y { get; set; }
    public MouseButtonKind Button { get; set; } = MouseButtonKind.Left;
    public ClickKind ClickType { get; set; } = ClickKind.Single;

    /// <summary>Pause after this click before the next step starts, in milliseconds.</summary>
    public int DelayAfterMs { get; set; } = 150;

    public SequenceStep Clone() => (SequenceStep)MemberwiseClone();
}

/// <summary>Walks through a click sequence step by step, optionally looping.</summary>
public sealed class SequenceEngine
{
    private readonly List<SequenceStep> _steps;
    private readonly bool _loop;
    private int _index;

    public SequenceEngine(IEnumerable<SequenceStep> steps, bool loop = true)
    {
        _steps = steps?.Where(s => s is not null).Select(s => s.Clone()).ToList() ?? new List<SequenceStep>();
        _loop = loop;
        _index = 0;
    }

    public int Count => _steps.Count;
    public bool IsEmpty => _steps.Count == 0;
    public bool Loop => _loop;
    public int Index => _index;
    public bool IsFinished { get; private set; }

    /// <summary>The step that will run next, or null when empty or finished.</summary>
    public SequenceStep? Current => IsEmpty || IsFinished ? null : _steps[_index];

    /// <summary>Moves to the next step. Returns false when the sequence is finished.</summary>
    public bool MoveNext()
    {
        if (IsEmpty) { IsFinished = true; return false; }
        if (_index + 1 < _steps.Count) { _index++; return true; }
        if (_loop) { _index = 0; return true; }
        IsFinished = true;
        return false;
    }

    public void Reset()
    {
        _index = 0;
        IsFinished = false;
    }

    /// <summary>Read-only view of the steps.</summary>
    public IReadOnlyList<SequenceStep> Steps => _steps;

    /// <summary>Total pause of all steps in milliseconds.</summary>
    public int TotalDelayMs => _steps.Sum(s => Math.Max(0, s.DelayAfterMs));
}

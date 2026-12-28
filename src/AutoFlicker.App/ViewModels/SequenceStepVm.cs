using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Threading;
using AutoFlicker.Core;
using Localization = AutoFlicker.Core.Localization;
using AutoFlicker.App.Resources;

namespace AutoFlicker.App.ViewModels;

/// <summary>A row in the sequence editor.</summary>
public sealed class SequenceStepVm : INotifyPropertyChanged
{
    private readonly SequenceStep _step;

    public SequenceStepVm(SequenceStep step, int number)
    {
        _step = step;
        Number = number;
    }

    public SequenceStep Model => _step;

    public int Number { get; set; }

    public int X
    {
        get => _step.X;
        set
        {
            if (_step.X == value) return;
            _step.X = value;
            OnPropertyChanged();
        }
    }

    public int Y
    {
        get => _step.Y;
        set
        {
            if (_step.Y == value) return;
            _step.Y = value;
            OnPropertyChanged();
        }
    }

    public int DelayAfterMs
    {
        get => _step.DelayAfterMs;
        set
        {
            var clamped = Math.Clamp(value, 0, 60_000);
            if (_step.DelayAfterMs == clamped) return;
            _step.DelayAfterMs = clamped;
            OnPropertyChanged();
        }
    }

    public bool IsDouble
    {
        get => _step.ClickType == ClickKind.Double;
        set
        {
            var type = value ? ClickKind.Double : ClickKind.Single;
            if (_step.ClickType == type) return;
            _step.ClickType = type;
            OnPropertyChanged();
        }
    }

    public string ButtonLabel => _step.Button switch
    {
        MouseButtonKind.Right => Localization.Get(Localizer.Instance.Language, "click.right"),
        MouseButtonKind.Middle => Localization.Get(Localizer.Instance.Language, "click.middle"),
        _ => Localization.Get(Localizer.Instance.Language, "click.left"),
    };

    public void RaiseLabel() => OnPropertyChanged(nameof(ButtonLabel));

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

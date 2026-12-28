using AutoFlicker.Core;

namespace AutoFlicker.Tests;

public class SequenceEngineTests
{
    private static List<SequenceStep> Steps(params int[] xs)
        => xs.Select((x, i) => new SequenceStep { X = x, Y = i, DelayAfterMs = 10 }).ToList();

    [Fact]
    public void EmptySequence_IsFinishedImmediately()
    {
        var engine = new SequenceEngine(Array.Empty<SequenceStep>());
        Assert.True(engine.IsEmpty);
        Assert.Null(engine.Current);
        Assert.False(engine.MoveNext());
        Assert.True(engine.IsFinished);
    }

    [Fact]
    public void Sequence_WalksThroughStepsInOrder()
    {
        var engine = new SequenceEngine(Steps(1, 2, 3), loop: false);
        Assert.Equal(1, engine.Current!.X);
        Assert.True(engine.MoveNext());
        Assert.Equal(2, engine.Current!.X);
        Assert.True(engine.MoveNext());
        Assert.Equal(3, engine.Current!.X);
        Assert.False(engine.MoveNext());
        Assert.Null(engine.Current);
        Assert.True(engine.IsFinished);
    }

    [Fact]
    public void LoopingSequence_StartsAgain()
    {
        var engine = new SequenceEngine(Steps(1, 2));
        Assert.True(engine.MoveNext());
        Assert.True(engine.MoveNext());
        Assert.Equal(1, engine.Current!.X);
        Assert.False(engine.IsFinished);
    }

    [Fact]
    public void Reset_StartsFromTheFirstStep()
    {
        var engine = new SequenceEngine(Steps(4, 5), loop: false);
        engine.MoveNext();
        engine.Reset();
        Assert.Equal(4, engine.Current!.X);
        Assert.False(engine.IsFinished);
    }

    [Fact]
    public void Steps_AreCopiedSoLaterChangesDoNotLeakIn()
    {
        var source = Steps(7, 8);
        var engine = new SequenceEngine(source);
        source[0].X = 99;
        Assert.Equal(7, engine.Current!.X);
    }

    [Fact]
    public void TotalDelay_SumsAllPauses()
    {
        var engine = new SequenceEngine(Steps(1, 2, 3));
        Assert.Equal(30, engine.TotalDelayMs);
    }

    [Fact]
    public void Sequence_CarriesButtonAndClickType()
    {
        var steps = new List<SequenceStep>
        {
            new() { X = 1, Y = 2, Button = MouseButtonKind.Right, ClickType = ClickKind.Double, DelayAfterMs = 42 },
        };
        var engine = new SequenceEngine(steps);
        Assert.Equal(MouseButtonKind.Right, engine.Current!.Button);
        Assert.Equal(ClickKind.Double, engine.Current!.ClickType);
        Assert.Equal(42, engine.Current!.DelayAfterMs);
    }
}

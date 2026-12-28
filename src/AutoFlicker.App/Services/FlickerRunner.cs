using System.Diagnostics;
using AutoFlicker.Core;

namespace AutoFlicker.App.Services;

/// <summary>Runs the clicking on its own high-priority thread.</summary>
internal sealed class FlickerRunner : IDisposable
{
    private Thread? _thread;
    private volatile bool _stopRequested;
    private volatile bool _paused;
    private readonly ManualResetEventSlim _gate = new(true);

    /// <summary>Clicks done and active run time.</summary>
    public event Action<int, TimeSpan>? Progress;

    /// <summary>Seconds left of the start delay.</summary>
    public event Action<int>? Countdown;

    /// <summary>Run ended: "finished", "stopped", "empty" or "error".</summary>
    public event Action<string>? Stopped;

    public bool IsRunning => _thread is { IsAlive: true };

    public bool IsPaused => _paused;

    public void Start(FlickerOptions options, IReadOnlyList<SequenceStep> sequence)
    {
        if (IsRunning) return;

        var settings = (options ?? throw new ArgumentNullException(nameof(options))).Clone();
        settings.Normalize();
        var steps = sequence?.Select(s => s.Clone()).ToList() ?? new List<SequenceStep>();

        _stopRequested = false;
        _paused = false;
        _gate.Set();

        _thread = new Thread(() => Run(settings, steps))
        {
            IsBackground = true,
            Name = "AutoFlicker",
            Priority = ThreadPriority.AboveNormal,
        };
        _thread.Start();
    }

    public void Stop()
    {
        _stopRequested = true;
        _paused = false;
        _gate.Set();
    }

    public void Pause()
    {
        if (!IsRunning) return;
        _paused = true;
        _gate.Reset();
    }

    public void Resume()
    {
        _paused = false;
        _gate.Set();
    }

    private void Run(FlickerOptions options, List<SequenceStep> steps)
    {
        var reason = "finished";
        try
        {
            if (options.StartDelayMs > 0 && !WaitForStart(options)) return;
            if (_stopRequested) return;

            switch (options.Mode)
            {
                case FlickerMode.Hold:
                    HoldUntilStop(options);
                    break;
                case FlickerMode.Sequence:
                    reason = RunSequence(options, steps);
                    break;
                default:
                    reason = ClickLoop(options);
                    break;
            }
        }
        catch (Exception)
        {
            reason = "error";
            _stopRequested = true;
        }
        finally
        {
            if (_stopRequested) reason = reason == "finished" ? "stopped" : reason;
            if (reason != "stopped" || _stopRequested)
                Stopped?.Invoke(reason);
        }
    }

    private bool WaitForStart(FlickerOptions options)
    {
        var watch = Stopwatch.StartNew();
        var lastSecond = -1;
        while (watch.ElapsedMilliseconds < options.StartDelayMs)
        {
            if (_stopRequested) return false;
            if (_paused) { _gate.Wait(50); continue; }
            var seconds = Math.Max(0, (int)Math.Ceiling((options.StartDelayMs - watch.ElapsedMilliseconds) / 1000.0));
            if (seconds != lastSecond)
            {
                lastSecond = seconds;
                Countdown?.Invoke(seconds);
            }
            Thread.Sleep(40);
        }
        Countdown?.Invoke(0);
        return !_stopRequested;
    }

    private string ClickLoop(FlickerOptions options)
    {
        var rng = new Random();
        var watch = Stopwatch.StartNew();
        var screen = NativeMouse.VirtualScreen();
        var clicks = 0;

        while (!_stopRequested)
        {
            if (_paused) { _gate.Wait(25); continue; }
            if (!RunPolicy.ShouldContinue(options, clicks, watch.Elapsed)) return "finished";

            var interval = IntervalEngine.NextIntervalMs(options, rng);
            var hold = IntervalEngine.EffectiveHoldMs(options, interval);
            PlaceCursor(options, rng, screen);

            if (options.ClickType == ClickKind.Double)
            {
                NativeMouse.Click(options.Button, hold);
                if (!PreciseWait(Math.Clamp(interval * 0.25, 8, 60))) break;
                NativeMouse.Click(options.Button, hold);
                clicks += 2;
            }
            else
            {
                NativeMouse.Click(options.Button, hold);
                clicks += 1;
            }

            Progress?.Invoke(clicks, watch.Elapsed);

            if (!PreciseWait(interval)) break;
        }

        return "stopped";
    }

    private string RunSequence(FlickerOptions options, List<SequenceStep> steps)
    {
        var engine = new SequenceEngine(steps, options.SequenceLoop);
        if (engine.IsEmpty) return "empty";

        var watch = Stopwatch.StartNew();
        var clicks = 0;
        var step = engine.Current;

        while (step is not null && !_stopRequested)
        {
            if (_paused) { _gate.Wait(25); continue; }
            if (!RunPolicy.ShouldContinue(options, clicks, watch.Elapsed)) return "finished";

            NativeMouse.MoveTo(step.X, step.Y);
            var hold = Math.Clamp(step.ClickType == ClickKind.Double ? 15 : (options.HoldDurationMs == 0 ? 0 : options.HoldDurationMs), 0, 200);

            if (step.ClickType == ClickKind.Double)
            {
                NativeMouse.Click(step.Button, hold);
                Thread.Sleep(30);
                NativeMouse.Click(step.Button, hold);
                clicks += 2;
            }
            else
            {
                NativeMouse.Click(step.Button, hold);
                clicks += 1;
            }

            Progress?.Invoke(clicks, watch.Elapsed);
            if (!PreciseWait(Math.Max(0, step.DelayAfterMs))) break;

            if (!engine.MoveNext()) return "finished";
            step = engine.Current;
        }

        return "stopped";
    }

    private void HoldUntilStop(FlickerOptions options)
    {
        var watch = Stopwatch.StartNew();
        var screen = NativeMouse.VirtualScreen();
        PlaceCursor(options, new Random(), screen);

        NativeMouse.Down(options.Button);
        Progress?.Invoke(1, TimeSpan.Zero);
        var lastReport = 0L;
        try
        {
            while (!_stopRequested)
            {
                if (_paused)
                {
                    NativeMouse.Up(options.Button);
                    _gate.Wait(30);
                    if (_stopRequested) break;
                    NativeMouse.Down(options.Button);
                }

                if (options.UseDurationLimit && watch.Elapsed.TotalMilliseconds >= options.DurationMs) break;

                if (watch.ElapsedMilliseconds - lastReport >= 200)
                {
                    lastReport = watch.ElapsedMilliseconds;
                    Progress?.Invoke(1, watch.Elapsed);
                }

                Thread.Sleep(15);
            }
        }
        finally
        {
            NativeMouse.Up(options.Button);
        }
    }

    private static void PlaceCursor(FlickerOptions options, Random rng, (int X, int Y, int Width, int Height) screen)
    {
        if (!options.UseFixedPosition) return;
        var (x, y) = options.RandomizePosition
            ? IntervalEngine.RandomPosition(options, rng, screen.Width, screen.Height)
            : (options.PositionX, options.PositionY);
        NativeMouse.MoveTo(x, y);
    }

    /// <summary>Waits the given time. Returns false when the run was stopped or paused.</summary>
    private bool PreciseWait(double milliseconds)
    {
        if (milliseconds <= 0) return !_stopRequested;
        var watch = Stopwatch.StartNew();
        var coarse = Math.Max(0, milliseconds - 13);

        while (watch.Elapsed.TotalMilliseconds < coarse)
        {
            if (_stopRequested || _paused) return false;
            Thread.Sleep(1);
        }

        while (watch.Elapsed.TotalMilliseconds < milliseconds)
        {
            if (_stopRequested || _paused) return false;
            Thread.SpinWait(120);
        }

        return !_stopRequested && !_paused;
    }

    public void Dispose()
    {
        Stop();
        _gate.Dispose();
    }
}

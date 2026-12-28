using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;

namespace AutoFlicker.App.Services;

/// <summary>
/// One instance per user session. A second start asks the first instance to
/// show its window. If no window can be brought back, the stale process is
/// stopped so the new start can take over.
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\AutoFlicker.SingleInstance";
    private const string ShowEventName = @"Local\AutoFlicker.ShowWindow";
    private const string ShownEventName = @"Local\AutoFlicker.WindowShown";

    private const int SwRestore = 9;
    private const int SwShow = 5;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpShowWindow = 0x0040;

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _showEvent;
    private readonly EventWaitHandle _shownEvent;
    private RegisteredWaitHandle? _wait;
    private Action? _showHandler;
    private bool _disposed;

    private SingleInstance(Mutex mutex)
    {
        _mutex = mutex;
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        _shownEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShownEventName);
    }

    public static bool TryAcquire(out SingleInstance? instance)
    {
        var mutex = new Mutex(false, MutexName);
        try
        {
            if (mutex.WaitOne(0))
            {
                instance = new SingleInstance(mutex);
                return true;
            }
        }
        catch (AbandonedMutexException)
        {
            // The old owner died. Take over instead of showing a false message.
            instance = new SingleInstance(mutex);
            return true;
        }

        mutex.Dispose();
        instance = null;
        return false;
    }

    public void Listen(Action show)
    {
        _showHandler = show;
        _wait = ThreadPool.RegisterWaitForSingleObject(
            _showEvent,
            (_, _) =>
            {
                var handler = _showHandler;
                if (handler is null) return;
                try
                {
                    Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (_disposed) return;
                        try
                        {
                            handler();
                        }
                        finally
                        {
                            _shownEvent.Set();
                        }
                    }));
                }
                catch (InvalidOperationException)
                {
                    // The app is shutting down.
                }
            },
            null,
            Timeout.Infinite,
            false);
    }

    /// <summary>Asks a running instance to show its window.</summary>
    public static bool SignalExisting()
    {
        try
        {
            using var show = EventWaitHandle.OpenExisting(ShowEventName);
            show.Set();
            return true;
        }
        catch (Exception ex) when (ex is WaitHandleCannotBeOpenedException or UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }

    /// <summary>Waits until the running instance says that it showed the window.</summary>
    public static bool WaitForShown(int milliseconds)
    {
        try
        {
            using var shown = EventWaitHandle.OpenExisting(ShownEventName);
            return shown.WaitOne(milliseconds);
        }
        catch (Exception ex) when (ex is WaitHandleCannotBeOpenedException or UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }

    /// <summary>Finds the main window of another AutoFlicker process and brings it to the front.</summary>
    public static bool ActivateExistingWindow()
    {
        var window = FindMainWindow();
        if (window == IntPtr.Zero) return false;

        ShowWindow(window, SwRestore);
        ShowWindow(window, SwShow);
        SetWindowPos(window, IntPtr.Zero, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpShowWindow);

        var foreground = GetForegroundWindow();
        var foregroundThread = foreground == IntPtr.Zero ? 0 : GetWindowThreadProcessId(foreground, out _);
        var targetThread = GetWindowThreadProcessId(window, out _);
        var attached = false;
        if (foregroundThread != 0 && targetThread != 0 && foregroundThread != targetThread)
            attached = AttachThreadInput(foregroundThread, targetThread, true);

        SetForegroundWindow(window);
        BringWindowToTop(window);
        SetFocus(window);

        if (attached) AttachThreadInput(foregroundThread, targetThread, false);
        return IsWindowVisible(window);
    }

    /// <summary>Stops old AutoFlicker processes that hold the mutex but show no window.</summary>
    public static bool TerminateOtherInstances()
    {
        var current = Process.GetCurrentProcess();
        var killed = false;

        foreach (var process in Process.GetProcessesByName(current.ProcessName))
        {
            if (process.Id == current.Id) continue;
            try
            {
                process.Kill();
                process.WaitForExit(3000);
                killed = true;
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
            {
                // Access denied or already gone. Try the next process.
            }
            finally
            {
                process.Dispose();
            }
        }

        current.Dispose();
        return killed;
    }

    private static IntPtr FindMainWindow()
    {
        var found = IntPtr.Zero;
        EnumWindows((window, _) =>
        {
            if (!IsAutoFlickerWindow(window)) return true;
            found = window;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    private static bool IsAutoFlickerWindow(IntPtr window)
    {
        GetWindowThreadProcessId(window, out var processId);
        if (processId == 0) return false;

        try
        {
            using var process = Process.GetProcessById((int)processId);
            if (process.Id == Environment.ProcessId) return false;
            if (!string.Equals(process.ProcessName, "AutoFlicker", StringComparison.OrdinalIgnoreCase))
                return false;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false;
        }

        var title = new StringBuilder(256);
        GetWindowText(window, title, title.Capacity);
        if (!string.Equals(title.ToString(), "AutoFlicker", StringComparison.Ordinal)) return false;

        var className = new StringBuilder(256);
        GetClassName(window, className, className.Capacity);
        return className.ToString().StartsWith("HwndWrapper", StringComparison.Ordinal) ||
               className.ToString().StartsWith("Window", StringComparison.Ordinal);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _wait?.Unregister(null);
        _showEvent.Dispose();
        _shownEvent.Dispose();
        try
        {
            _mutex.ReleaseMutex();
        }
        catch (ApplicationException)
        {
            // The mutex was already released.
        }
        _mutex.Dispose();
    }

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder text, int count);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, StringBuilder text, int count);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool BringWindowToTop(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr SetFocus(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint attachFrom, uint attachTo, bool attach);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(
        IntPtr window, IntPtr insertAfter,
        int x, int y, int width, int height, uint flags);
}

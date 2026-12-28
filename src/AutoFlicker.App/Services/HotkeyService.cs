using System.Runtime.InteropServices;
using System.Windows.Interop;
using AutoFlicker.Core;

namespace AutoFlicker.App.Services;

/// <summary>Registers global hotkeys on a hidden message window.</summary>
internal sealed class HotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int IdStart = 0xA101;
    private const int IdPause = 0xA102;
    private const int IdEmergency = 0xA103;

    private readonly HwndSource _source;
    private readonly IntPtr _handle;
    private (Hotkey Start, Hotkey Pause, Hotkey Emergency) _current;

    public event Action? StartStopRequested;
    public event Action? PauseRequested;
    public event Action? EmergencyRequested;

    public HotkeyService()
    {
        var parameters = new HwndSourceParameters("AutoFlickerHotkeys")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0,
            ParentWindow = new IntPtr(-3), // HWND_MESSAGE: message-only window
        };
        _source = new HwndSource(parameters);
        _source.AddHook(Hook);
        _handle = _source.Handle;
    }

    /// <summary>
    /// Registers the three hotkeys. When one fails, the previous set is restored
    /// and the name of the failing role is written to <paramref name="failedRole"/>.
    /// </summary>
    public bool TryRegister(Hotkey start, Hotkey pause, Hotkey emergency, out string failedRole)
    {
        failedRole = "";
        var previous = _current;
        UnregisterAll();

        if (Register(IdStart, start)) { }
        else { failedRole = "start"; Restore(previous); return false; }

        if (Register(IdPause, pause)) { }
        else { failedRole = "pause"; Restore(previous); return false; }

        if (Register(IdEmergency, emergency)) { }
        else { failedRole = "emergency"; Restore(previous); return false; }

        _current = (start, pause, emergency);
        return true;
    }

    private void Restore((Hotkey Start, Hotkey Pause, Hotkey Emergency) previous)
    {
        UnregisterAll();
        if (!previous.Start.IsValid) return;
        Register(IdStart, previous.Start);
        Register(IdPause, previous.Pause);
        Register(IdEmergency, previous.Emergency);
        _current = previous;
    }

    private bool Register(int id, Hotkey hotkey)
    {
        if (!hotkey.IsValid) return false;
        return RegisterHotKey(_handle, id, hotkey.Modifiers, (uint)hotkey.VirtualKey);
    }

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != WmHotkey) return IntPtr.Zero;
        switch (wParam.ToInt32())
        {
            case IdStart:
                StartStopRequested?.Invoke();
                handled = true;
                break;
            case IdPause:
                PauseRequested?.Invoke();
                handled = true;
                break;
            case IdEmergency:
                EmergencyRequested?.Invoke();
                handled = true;
                break;
        }
        return IntPtr.Zero;
    }

    private void UnregisterAll()
    {
        foreach (var id in new[] { IdStart, IdPause, IdEmergency })
            UnregisterHotKey(_handle, id);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public void Dispose()
    {
        UnregisterAll();
        _source.RemoveHook(Hook);
        _source.Dispose();
    }
}

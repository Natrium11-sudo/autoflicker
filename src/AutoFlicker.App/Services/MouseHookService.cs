using System.Runtime.InteropServices;

namespace AutoFlicker.App.Services;

/// <summary>Records real mouse clicks anywhere on the desktop.</summary>
internal sealed class MouseHookService : IDisposable
{
    private const int WhMouseLl = 14;
    private const int WmLButtonDown = 0x0201;
    private const int WmRButtonDown = 0x0204;
    private const int WmMButtonDown = 0x0207;

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct MsllHookStruct
    {
        public int X;
        public int Y;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    private readonly HookProc _proc;
    private IntPtr _hook = IntPtr.Zero;
    private DateTime _ignoreUntil = DateTime.MinValue;

    public event Action<int, int, Core.MouseButtonKind>? Clicked;

    public MouseHookService()
    {
        _proc = Callback;
    }

    public bool IsActive => _hook != IntPtr.Zero;

    /// <summary>Starts listening. Clicks during the first <paramref name="ignoreMs"/> ms are skipped.</summary>
    public bool Start(int ignoreMs = 350)
    {
        if (IsActive) return true;
        _ignoreUntil = DateTime.UtcNow.AddMilliseconds(ignoreMs);
        _hook = SetWindowsHookEx(WhMouseLl, _proc, GetModuleHandle(null), 0);
        return IsActive;
    }

    public void Stop()
    {
        if (_hook == IntPtr.Zero) return;
        UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
    }

    private IntPtr Callback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && DateTime.UtcNow >= _ignoreUntil)
        {
            try
            {
                var message = wParam.ToInt32();
                var button = message switch
                {
                    WmLButtonDown => Core.MouseButtonKind.Left,
                    WmRButtonDown => Core.MouseButtonKind.Right,
                    WmMButtonDown => Core.MouseButtonKind.Middle,
                    _ => (Core.MouseButtonKind?)null,
                };

                if (button.HasValue)
                {
                    var data = Marshal.PtrToStructure<MsllHookStruct>(lParam);
                    Clicked?.Invoke(data.X, data.Y, button.Value);
                }
            }
            catch (Exception)
            {
                // Never let the hook throw into Windows.
            }
        }

        return CallNextHookEx(_hook, code, wParam, lParam);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int hookType, HookProc callback, IntPtr module, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? moduleName);

    public void Dispose() => Stop();
}

using System.Runtime.InteropServices;
using AutoFlicker.Core;

namespace AutoFlicker.App.Services;

/// <summary>Sends real mouse input to Windows.</summary>
internal static class NativeMouse
{
    private const uint InputMouse = 0;
    private const uint LeftDown = 0x0002;
    private const uint LeftUp = 0x0004;
    private const uint RightDown = 0x0008;
    private const uint RightUp = 0x0010;
    private const uint MiddleDown = 0x0020;
    private const uint MiddleUp = 0x0040;

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public MouseInput Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point point);

    private static void Send(uint flag)
    {
        var inputs = new[] { new Input { Type = InputMouse, Mouse = new MouseInput { Flags = flag } } };
        SendInput(1, inputs, Marshal.SizeOf<Input>());
    }

    private static (uint Down, uint Up) FlagsFor(MouseButtonKind button) => button switch
    {
        MouseButtonKind.Right => (RightDown, RightUp),
        MouseButtonKind.Middle => (MiddleDown, MiddleUp),
        _ => (LeftDown, LeftUp),
    };

    public static void Down(MouseButtonKind button) => Send(FlagsFor(button).Down);

    public static void Up(MouseButtonKind button) => Send(FlagsFor(button).Up);

    public static void MoveTo(int x, int y) => SetCursorPos(x, y);

    /// <summary>One press and release, with the button held for <paramref name="holdMs"/>.</summary>
    public static void Click(MouseButtonKind button, int holdMs)
    {
        var (down, up) = FlagsFor(button);
        Send(down);
        if (holdMs > 0)
        {
            var until = Environment.TickCount64 + holdMs;
            while (Environment.TickCount64 < until) Thread.SpinWait(200);
        }
        Send(up);
    }

    public static (int X, int Y) CursorPosition()
    {
        if (GetCursorPos(out var point)) return (point.X, point.Y);
        return (0, 0);
    }

    /// <summary>Full desktop area, including all monitors.</summary>
    public static (int X, int Y, int Width, int Height) VirtualScreen()
    {
        var bounds = System.Windows.Forms.SystemInformation.VirtualScreen;
        return (bounds.X, bounds.Y, bounds.Width, bounds.Height);
    }
}

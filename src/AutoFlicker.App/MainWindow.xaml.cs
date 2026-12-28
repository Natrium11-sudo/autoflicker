using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using AutoFlicker.App.ViewModels;
using AutoFlicker.Core;

namespace AutoFlicker.App;

public partial class MainWindow : Window
{
    private const int DwmwaWindowCornerPreference = 33;

    private readonly MainViewModel _viewModel;
    private bool _forceClose;

    public MainWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;
        ApplySavedBounds();

        viewModel.ShowWindowRequested += ShowFromTray;
        viewModel.ExitRequested += () =>
        {
            _forceClose = true;
            Close();
        };
        viewModel.TopMostChanged += value => Topmost = value;

        SourceInitialized += (_, _) => ApplyRoundedCorners();
        Loaded += (_, _) =>
        {
            MaxHeight = SystemParameters.MaximizedPrimaryScreenHeight;
            MaxWidth = SystemParameters.MaximizedPrimaryScreenWidth;
            Topmost = viewModel.TopMost;
        };
        Closing += OnClosing;
    }

    private void ApplySavedBounds()
    {
        var work = SystemParameters.WorkArea;
        ApplyMinimumSize(work);
        var bounds = WindowPlacement.Fit(
            _viewModel.Settings.WindowLeft,
            _viewModel.Settings.WindowTop,
            _viewModel.Settings.WindowWidth,
            _viewModel.Settings.WindowHeight,
            new ScreenArea(work.Left, work.Top, work.Width, work.Height));

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = bounds.Left;
        Top = bounds.Top;
        Width = bounds.Width;
        Height = bounds.Height;
    }

    private void EnsureVisibleOnScreen()
    {
        var work = SystemParameters.WorkArea;
        ApplyMinimumSize(work);
        var bounds = WindowPlacement.Fit(
            Left,
            Top,
            Width,
            Height,
            new ScreenArea(work.Left, work.Top, work.Width, work.Height));

        Left = bounds.Left;
        Top = bounds.Top;
        Width = bounds.Width;
        Height = bounds.Height;
    }

    private void ApplyMinimumSize(Rect work)
    {
        // On very small or highly scaled screens the window must still fit.
        MinWidth = Math.Min(WindowPlacement.MinWidth, work.Width);
        MinHeight = Math.Min(WindowPlacement.MinHeight, work.Height);
    }

    private void ApplyRoundedCorners()
    {
        try
        {
            var handle = new WindowInteropHelper(this).Handle;
            var preference = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(handle, DwmwaWindowCornerPreference, ref preference, sizeof(int));
        }
        catch (Exception)
        {
            // Windows 10 has square corners. That is fine.
        }
    }

    internal void ShowFromTray()
    {
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        if (WindowState != WindowState.Maximized) EnsureVisibleOnScreen();
        Activate();
        Topmost = true;
        Topmost = _viewModel.TopMost;
        Focus();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed) return;
        if (e.ClickCount == 2)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // DragMove can throw when the mouse button was released very early.
        }
    }

    private void Minimize_Click(object sender, MouseButtonEventArgs e) => WindowState = WindowState.Minimized;

    private void Close_Click(object sender, MouseButtonEventArgs e) => Close();

    private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox box) return;
        e.Handled = true;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin or Key.None)
            return;

        if (key == Key.Escape)
        {
            Keyboard.ClearFocus();
            return;
        }

        var virtualKey = KeyInterop.VirtualKeyFromKey(key);
        if (virtualKey == 0) return;

        var modifiers = Keyboard.Modifiers;
        var hotkey = new Hotkey(
            virtualKey,
            modifiers.HasFlag(ModifierKeys.Control),
            modifiers.HasFlag(ModifierKeys.Alt),
            modifiers.HasFlag(ModifierKeys.Shift),
            modifiers.HasFlag(ModifierKeys.Windows));

        if (_viewModel.TrySetHotkey(box.Tag as string ?? "start", hotkey))
            Keyboard.ClearFocus();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!_forceClose && _viewModel.Settings.TrayEnabled && _viewModel.IsRunning)
        {
            e.Cancel = true;
            Hide();
            _viewModel.NotifyTrayBalloon();
            return;
        }

        var bounds = WindowState == WindowState.Normal
            ? new Rect(Left, Top, Width, Height)
            : RestoreBounds;
        if (!bounds.IsEmpty && double.IsFinite(bounds.Left) && double.IsFinite(bounds.Top))
        {
            _viewModel.Settings.WindowLeft = bounds.Left;
            _viewModel.Settings.WindowTop = bounds.Top;
        }
        if (!bounds.IsEmpty && double.IsFinite(bounds.Width) && bounds.Width > 0)
            _viewModel.Settings.WindowWidth = bounds.Width;
        if (!bounds.IsEmpty && double.IsFinite(bounds.Height) && bounds.Height > 0)
            _viewModel.Settings.WindowHeight = bounds.Height;
        _viewModel.SaveNow();
        _viewModel.Dispose();
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}

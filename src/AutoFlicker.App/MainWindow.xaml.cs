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
        var settings = _viewModel.Settings;
        Width = Math.Max(MinWidth, settings.WindowWidth > 200 ? settings.WindowWidth : 1220);
        Height = Math.Max(MinHeight, settings.WindowHeight > 200 ? settings.WindowHeight : 820);

        if (settings.WindowLeft is { } left && settings.WindowTop is { } top)
        {
            var screen = SystemParameters.VirtualScreenLeft;
            var screenTop = SystemParameters.VirtualScreenTop;
            var width = SystemParameters.VirtualScreenWidth;
            var height = SystemParameters.VirtualScreenHeight;
            var visible = left + 100 > screen && left < screen + width - 100 &&
                          top + 60 > screenTop && top < screenTop + height - 60;
            if (visible)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = left;
                Top = top;
            }
        }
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

    private void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
        Topmost = true;
        Topmost = _viewModel.TopMost;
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

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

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

        _viewModel.Settings.WindowLeft = Left;
        _viewModel.Settings.WindowTop = Top;
        _viewModel.Settings.WindowWidth = Width;
        _viewModel.Settings.WindowHeight = Height;
        _viewModel.SaveNow();
        _viewModel.Dispose();
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}

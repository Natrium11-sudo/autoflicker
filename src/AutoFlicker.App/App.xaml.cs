using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using AutoFlicker.App.Services;
using AutoFlicker.App.ViewModels;
using AutoFlicker.Core;

namespace AutoFlicker.App;

public partial class App : Application
{
    private Mutex? _instanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        var arguments = e.Args ?? Array.Empty<string>();
        var screenshotIndex = Array.FindIndex(arguments, a => string.Equals(a, "--screenshots", StringComparison.OrdinalIgnoreCase));
        if (screenshotIndex >= 0)
        {
            var folder = screenshotIndex + 1 < arguments.Length
                ? arguments[screenshotIndex + 1]
                : Path.Combine(AppContext.BaseDirectory, "screenshots");
            ScreenshotService.Generate(folder);
            Shutdown(0);
            return;
        }

        _instanceMutex = new Mutex(true, "AutoFlicker.SingleInstance", out var isFirstInstance);
        if (!isFirstInstance)
        {
            var settings = new SettingsService().Load();
            var text = settings.Language == "en"
                ? "AutoFlicker is already running. Look for the window or the tray icon."
                : "AutoFlicker läuft schon. Schau nach dem Fenster oder dem Symbol im Infobereich.";
            MessageBox.Show(text, "AutoFlicker", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown(0);
            return;
        }

        var viewModel = new MainViewModel(new SettingsService());
        var window = new MainWindow(viewModel);
        MainWindow = window;
        window.Show();
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            MessageBox.Show(e.Exception.Message, "AutoFlicker", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception)
        {
            // Nothing else to do.
        }
        e.Handled = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instanceMutex?.Dispose();
        base.OnExit(e);
    }
}

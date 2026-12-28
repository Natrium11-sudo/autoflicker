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
    private static bool _headless;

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
            _headless = true;
            StartScreenshotWatchdog(folder);
            try
            {
                ScreenshotService.Generate(folder);
                Console.Out.WriteLine("Screenshot mode finished. Files in: " + folder);
                Console.Out.Flush();
                Shutdown(0);
            }
            catch (Exception ex)
            {
                WriteHeadlessError(folder, ex);
                Shutdown(1);
            }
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

    private static void StartScreenshotWatchdog(string folder)
    {
        var watchdog = new Thread(() =>
        {
            Thread.Sleep(150_000);
            try
            {
                Console.Error.WriteLine("Screenshot mode did not finish within 150 seconds.");
                Console.Error.Flush();
                File.WriteAllText(Path.Combine(folder, "screenshot-error.log"), "Timeout: screenshot mode did not finish within 150 seconds." + Environment.NewLine);
            }
            catch (Exception)
            {
                // Nothing else to do.
            }
            Environment.Exit(2);
        })
        {
            IsBackground = true,
            Name = "ScreenshotWatchdog",
        };
        watchdog.Start();
    }

    private static void WriteHeadlessError(string folder, Exception ex)
    {
        try
        {
            Console.Error.WriteLine("Screenshot mode failed:");
            Console.Error.WriteLine(ex);
            Console.Error.Flush();
        }
        catch (Exception)
        {
            // Console may be gone.
        }
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "screenshot-error.log"), ex.ToString() + Environment.NewLine);
        }
        catch (Exception)
        {
            // Nothing else to do.
        }
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        if (_headless)
        {
            try
            {
                Console.Error.WriteLine("Unhandled exception in screenshot mode:");
                Console.Error.WriteLine(e.Exception);
                Console.Error.Flush();
            }
            catch (Exception)
            {
                // Console may be gone.
            }
            e.Handled = true;
            Shutdown(1);
            return;
        }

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

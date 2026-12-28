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
    private SingleInstance? _singleInstance;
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

        SingleInstance? singleInstance = null;
        for (var attempt = 0; attempt < 4; attempt++)
        {
            if (SingleInstance.TryAcquire(out singleInstance)) break;

            var recovery = RecoverRunningInstance();
            if (recovery == Recovery.Activated)
            {
                Shutdown(0);
                return;
            }
            if (recovery == Recovery.Failed)
            {
                ShowAlreadyRunningMessage();
                Shutdown(0);
                return;
            }

            // The old process was stopped. Give Windows a moment to release the mutex.
            Thread.Sleep(300);
        }

        if (singleInstance is null)
        {
            ShowAlreadyRunningMessage();
            Shutdown(0);
            return;
        }

        _singleInstance = singleInstance;
        var viewModel = new MainViewModel(new SettingsService());
        var window = new MainWindow(viewModel);
        MainWindow = window;
        singleInstance.Listen(window.ShowFromTray);
        window.Show();
    }

    private enum Recovery
    {
        Activated,
        Restart,
        Failed,
    }

    private static Recovery RecoverRunningInstance()
    {
        // The first instance may not have created its event yet. Try again.
        SingleInstance.SignalExisting();
        var deadline = Environment.TickCount64 + 6000;
        while (Environment.TickCount64 < deadline)
        {
            if (SingleInstance.ActivateExistingWindow()) return Recovery.Activated;
            if (SingleInstance.WaitForShown(100)) return Recovery.Activated;
            Thread.Sleep(100);
        }

        if (SingleInstance.ActivateExistingWindow()) return Recovery.Activated;

        // The old process holds the mutex but has no usable window. Stop it and start again.
        return SingleInstance.TerminateOtherInstances() ? Recovery.Restart : Recovery.Failed;
    }

    private static void ShowAlreadyRunningMessage()
    {
        var settings = new SettingsService().Load();
        var text = settings.Language == "en"
            ? "AutoFlicker is already running, but its window could not be opened. End AutoFlicker in Task Manager, then start it again."
            : "AutoFlicker läuft schon, aber das Fenster konnte nicht geöffnet werden. Beende AutoFlicker im Task-Manager und starte es neu.";
        MessageBox.Show(text, "AutoFlicker", MessageBoxButton.OK, MessageBoxImage.Information);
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
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}

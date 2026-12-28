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

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex) StartupLog.Write(ex);
            else StartupLog.Write(args.ExceptionObject?.ToString() ?? "Unknown unhandled exception");
        };
        DispatcherUnhandledException += OnUnhandledException;

        try
        {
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

            // Single instance: never block the start. If an old instance has a
            // visible window, hand over to it. Otherwise take over, even when
            // the old process cannot be stopped.
            SingleInstance? singleInstance = null;
            for (var attempt = 0; attempt < 5; attempt++)
            {
                var acquired = false;
                try
                {
                    acquired = SingleInstance.TryAcquire(out singleInstance);
                }
                catch (Exception ex)
                {
                    StartupLog.Write(ex);
                    singleInstance = null;
                    acquired = false;
                }

                if (acquired) break;

                // Another instance holds the mutex. Show its window if possible.
                var activated = false;
                try
                {
                    activated = SingleInstance.ActivateExistingWindow();
                }
                catch (Exception ex)
                {
                    StartupLog.Write(ex);
                }

                if (activated)
                {
                    ShowAlreadyRunningMessage();
                    Shutdown(0);
                    return;
                }

                // Give the running instance a short chance to show its window.
                try
                {
                    SingleInstance.SignalExisting();
                }
                catch (Exception ex)
                {
                    StartupLog.Write(ex);
                }

                for (var i = 0; i < 5; i++)
                {
                    Thread.Sleep(100);
                    try
                    {
                        if (SingleInstance.ActivateExistingWindow())
                        {
                            activated = true;
                            break;
                        }
                    }
                    catch (Exception ex)
                    {
                        StartupLog.Write(ex);
                    }
                }

                if (activated)
                {
                    ShowAlreadyRunningMessage();
                    Shutdown(0);
                    return;
                }

                // The old process holds the mutex but shows no window. Stop it
                // and retry. If stopping fails, we still continue below.
                try
                {
                    SingleInstance.TerminateOtherInstances();
                }
                catch (Exception ex)
                {
                    StartupLog.Write(ex);
                }

                Thread.Sleep(300);
            }

            if (singleInstance is null)
            {
                StartupLog.Write("Single-instance lock could not be acquired; starting anyway.");
            }

            _singleInstance = singleInstance;
            var viewModel = new MainViewModel(new SettingsService());
            var window = new MainWindow(viewModel);
            MainWindow = window;
            if (singleInstance is not null)
            {
                try
                {
                    singleInstance.Listen(window.ShowFromTray);
                }
                catch (Exception ex)
                {
                    StartupLog.Write(ex);
                }
            }

            window.Show();
            window.Activate();
            try
            {
                window.Topmost = true;
                window.Topmost = viewModel.TopMost;
            }
            catch (Exception ex)
            {
                StartupLog.Write(ex);
            }
        }
        catch (Exception ex)
        {
            StartupLog.Write(ex);
            try
            {
                MessageBox.Show(
                    "AutoFlicker konnte nicht starten.\nLog: " + StartupLog.Path,
                    "AutoFlicker",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (Exception)
            {
                // Nothing else to do.
            }
            Shutdown(1);
        }
    }

    private static void ShowAlreadyRunningMessage()
    {
        try
        {
            var settings = new SettingsService().Load();
            var text = settings.Language == "en"
                ? "AutoFlicker is already running. Its window has been brought to the front."
                : "AutoFlicker läuft schon. Das Fenster wurde in den Vordergrund geholt.";
            MessageBox.Show(text, "AutoFlicker", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            StartupLog.Write(ex);
        }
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
        StartupLog.Write(ex);
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        StartupLog.Write(e.Exception);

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
            MessageBox.Show(e.Exception.Message + "\n\nLog: " + StartupLog.Path, "AutoFlicker", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception)
        {
            // Nothing else to do.
        }
        e.Handled = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _singleInstance?.Dispose();
        }
        catch (Exception ex)
        {
            StartupLog.Write(ex);
        }
        base.OnExit(e);
    }
}

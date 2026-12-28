using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AutoFlicker.App.ViewModels;
using AutoFlicker.Core;

namespace AutoFlicker.App.Services;

/// <summary>
/// Renders the window without a visible desktop so the build can make
/// documentation screenshots on a Windows runner.
/// </summary>
internal static class ScreenshotService
{
    private const double Width = 1240;
    private const double Height = 840;

    public static void Generate(string folder)
    {
        Directory.CreateDirectory(folder);
        Console.Out.WriteLine("Screenshot mode started. Output folder: " + folder);
        Console.Out.Flush();
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

        var viewModel = new MainViewModel(new SettingsService(), systemIntegration: false);
        var window = new MainWindow(viewModel);
        var root = (FrameworkElement)window.Content;
        window.Content = null;
        root.DataContext = viewModel;
        root.Width = Width;
        root.Height = Height;

        viewModel.Settings.Options.ClicksPerSecond = 12;

        Save(root, viewModel, "neon", "01-simple-neon.png", pro: false, folder);
        Save(root, viewModel, "midnight", "02-simple-midnight.png", pro: false, folder);
        Save(root, viewModel, "daylight", "03-simple-daylight.png", pro: false, folder);

        SeedSequence(viewModel);
        Save(root, viewModel, "midnight", "04-pro-midnight.png", pro: true, folder);
        Save(root, viewModel, "vaporwave", "05-pro-vaporwave.png", pro: true, folder);

        viewModel.Dispose();
    }

    private static void SeedSequence(MainViewModel viewModel)
    {
        viewModel.Steps.Clear();
        viewModel.AddStep(new SequenceStep { X = 640, Y = 420, DelayAfterMs = 900 });
        viewModel.AddStep(new SequenceStep { X = 980, Y = 420, Button = MouseButtonKind.Right, DelayAfterMs = 450 });
        viewModel.AddStep(new SequenceStep { X = 810, Y = 620, ClickType = ClickKind.Double, DelayAfterMs = 1200 });
    }

    private static void Save(FrameworkElement root, MainViewModel viewModel, string themeId, string fileName, bool pro, string folder)
    {
        Console.Out.WriteLine("Rendering " + fileName);
        Console.Out.Flush();
        viewModel.ThemeId = themeId;
        viewModel.ApplyDemoState();
        viewModel.IsProTab = pro;

        // Let binding and layout work finish before rendering.
        root.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
        root.Measure(new System.Windows.Size(Width, Height));
        root.Arrange(new System.Windows.Rect(0, 0, Width, Height));
        root.UpdateLayout();
        root.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);

        const double scale = 1.5;
        var bitmap = new RenderTargetBitmap(
            (int)Math.Round(Width * scale),
            (int)Math.Round(Height * scale),
            96 * scale,
            96 * scale,
            PixelFormats.Pbgra32);
        bitmap.Render(root);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(Path.Combine(folder, fileName));
        encoder.Save(stream);
    }
}

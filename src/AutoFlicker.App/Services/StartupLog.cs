using System.IO;

namespace AutoFlicker.App.Services;

/// <summary>Writes startup problems to a file that the user can find again.</summary>
internal static class StartupLog
{
    public static string Path
    {
        get
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(appData)) appData = AppContext.BaseDirectory;
            return System.IO.Path.Combine(appData, "AutoFlicker", "startup.log");
        }
    }

    public static void Write(Exception exception)
    {
        try
        {
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.AppendAllText(Path,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception)
        {
            // The log is a help, not a reason to fail again.
        }
    }

    public static void Write(string message)
    {
        try
        {
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.AppendAllText(Path,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception)
        {
            // The log is a help, not a reason to fail again.
        }
    }
}

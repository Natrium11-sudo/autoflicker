using System.IO;
using AutoFlicker.Core;

namespace AutoFlicker.App.Services;

/// <summary>Stores settings next to the user's app data. No network, no registry.</summary>
public sealed class SettingsService
{
    public SettingsService()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrWhiteSpace(appData)) appData = AppContext.BaseDirectory;
        Folder = Path.Combine(appData, "AutoFlicker");
        SettingsPath = Path.Combine(Folder, "settings.json");
    }

    public string Folder { get; }

    public string SettingsPath { get; }

    public AppSettings Load() => SettingsSerializer.Load(SettingsPath);

    public void Save(AppSettings settings)
    {
        try
        {
            SettingsSerializer.Save(SettingsPath, settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A read-only folder must never break the app.
        }
    }

    public void ExportProfile(string path, Profile profile) => SettingsSerializer.ExportProfile(path, profile);

    public Profile? ImportProfile(string path) => SettingsSerializer.ImportProfile(path);

    public static string SafeFileName(string name)
    {
        var cleaned = string.Concat(name.Where(c => !Path.GetInvalidFileNameChars().Contains(c))).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "autoflicker-profil" : cleaned;
    }
}

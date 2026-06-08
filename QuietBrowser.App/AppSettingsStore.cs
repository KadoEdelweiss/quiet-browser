using System.Text.Json;
using QuietBrowser.Core;

namespace QuietBrowser.App;

public sealed class AppSettingsStore
{
    private readonly string _settingsPath;

    public AppSettingsStore()
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "QuietBrowser");
        Directory.CreateDirectory(directory);
        _settingsPath = Path.Combine(directory, "settings.json");
    }

    public BrowserSettings Load()
    {
        if (!File.Exists(_settingsPath))
        {
            return new BrowserSettings();
        }

        try
        {
            var json = File.ReadAllText(_settingsPath);
            return (JsonSerializer.Deserialize<BrowserSettings>(json) ?? new BrowserSettings()).Normalize();
        }
        catch
        {
            return new BrowserSettings();
        }
    }

    public void Save(BrowserSettings settings)
    {
        var json = JsonSerializer.Serialize(settings.Normalize(), new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_settingsPath, json);
    }
}

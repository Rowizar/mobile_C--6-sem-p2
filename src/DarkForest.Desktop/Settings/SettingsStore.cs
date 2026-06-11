using System.Text.Json;
using System.Text.Json.Serialization;

namespace DarkForest.Desktop.Settings;

/// <summary>
/// Loads and saves <see cref="AppSettings"/> as JSON under the user's app-data
/// directory. Both operations are best-effort: a missing or corrupt file yields
/// defaults, and IO failures on save are swallowed — settings should never crash the app.
/// </summary>
public static class SettingsStore
{
    private static readonly string SettingsDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DarkForest");

    private static readonly string SettingsFile = Path.Combine(SettingsDir, "settings.json");

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }, // enums as readable names
    };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile), Options) ?? new AppSettings();
        }
        catch
        {
            // Unreadable or corrupt settings → start from defaults rather than failing.
        }

        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            File.WriteAllText(SettingsFile, JsonSerializer.Serialize(settings, Options));
        }
        catch
        {
            // Best-effort persistence; ignore IO errors.
        }
    }
}

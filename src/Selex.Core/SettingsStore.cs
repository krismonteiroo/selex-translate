using System.Text.Json;

namespace Selex.Core;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    public string FilePath { get; }

    public SettingsStore(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Settings path cannot be empty.", nameof(filePath));
        }

        FilePath = filePath;
    }

    public static string DefaultPath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "selex-translate",
            "settings.json");

    public SelexSettings Load()
    {
        if (!File.Exists(FilePath))
        {
            return SelexSettings.CreateDefault();
        }

        try
        {
            var json = File.ReadAllText(FilePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return SelexSettings.CreateDefault();
            }

            var parsed = JsonSerializer.Deserialize<SelexSettings>(json, JsonOptions);
            return parsed is null ? SelexSettings.CreateDefault() : parsed.Normalize();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return SelexSettings.CreateDefault();
        }
    }

    public void Save(SelexSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var normalized = settings.Normalize();
        var directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(normalized, JsonOptions);
        var tempPath = $"{FilePath}.tmp";
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, FilePath, overwrite: true);
    }
}

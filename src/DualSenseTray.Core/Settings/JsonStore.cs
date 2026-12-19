using System.Text.Json;

namespace DualSenseTray.Core.Settings;

/// <summary>Loads and saves one JSON file. Missing or unreadable files give the defaults; saves are atomic.</summary>
public sealed class JsonStore<T>(string path, T defaults)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public T Load()
    {
        try
        {
            if (!File.Exists(path)) return defaults;
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options) ?? defaults;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return defaults;
        }
    }

    /// <summary>Saves, returning false instead of throwing if the file can't be written.</summary>
    public bool TrySave(T value)
    {
        try
        {
            Save(value);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public void Save(T value)
    {
        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, Options));
        File.Move(tmp, path, overwrite: true);
    }
}

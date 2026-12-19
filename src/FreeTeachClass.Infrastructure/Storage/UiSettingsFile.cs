using System.Text.Json;

namespace FreeTeachClass.Infrastructure.Storage;

/// <summary>
/// Tiny key-value JSON preferences file. Updates merge into the existing
/// document so unrelated preferences survive; missing, corrupt or unreadable
/// files degrade gracefully.
/// </summary>
public sealed class UiSettingsFile
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    private readonly string _filePath;
    private readonly object _gate = new();

    public UiSettingsFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A settings file path is required.", nameof(filePath));
        }

        _filePath = filePath;
    }

    public string? Read(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return null;
        }

        lock (_gate)
        {
            var settings = TryRead();
            return settings is not null && settings.TryGetValue(key, out var value) ? value : null;
        }
    }

    public void Write(string key, string value)
    {
        if (string.IsNullOrEmpty(key))
        {
            throw new ArgumentException("A setting key is required.", nameof(key));
        }

        lock (_gate)
        {
            var settings = TryRead() ?? new Dictionary<string, string>(StringComparer.Ordinal);
            settings[key] = value;
            TryWrite(settings);
        }
    }

    public void Write(IReadOnlyDictionary<string, string> updates)
    {
        if (updates is null)
        {
            throw new ArgumentNullException(nameof(updates));
        }

        lock (_gate)
        {
            var settings = TryRead() ?? new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (key, value) in updates)
            {
                if (!string.IsNullOrEmpty(key))
                {
                    settings[key] = value;
                }
            }

            TryWrite(settings);
        }
    }

    private Dictionary<string, string>? TryRead()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return null;
            }

            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json);
        }
        catch (Exception ex) when (ex is IOException
                                       or UnauthorizedAccessException
                                       or JsonException
                                       or NotSupportedException)
        {
            // Missing, corrupt or unreadable settings behave as empty.
            return null;
        }
    }

    private void TryWrite(Dictionary<string, string> settings)
    {
        try
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(settings, SerializerOptions);
            var tempPath = _filePath + ".tmp";
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException
                                       or UnauthorizedAccessException
                                       or NotSupportedException)
        {
            // Preferences are best effort.
        }
    }
}

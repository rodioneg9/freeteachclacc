using FreeTeachClass.Infrastructure.Storage;

namespace FreeTeachClass.App;

/// <summary>
/// Tiny key-value JSON store for UI preferences (theme, window state).
/// Deliberately separate from the Classroom data cache.
/// </summary>
public static class UiSettingsStore
{
    private static readonly UiSettingsFile File = new(AppDirectories.UiSettingsFile);

    public static string? Read() => File.Read("theme");

    public static void Write(Dictionary<string, string> values) => File.Write(values);
}

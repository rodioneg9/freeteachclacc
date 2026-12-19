namespace FreeTeachClass.Application.Services;

public enum AppTheme
{
    System,
    Light,
    Dark,
}

/// <summary>
/// Pure parsing/serialization of the persisted theme preference. Unknown,
/// empty or malformed stored values safely fall back to <see cref="AppTheme.System"/>.
/// </summary>
public static class ThemePreference
{
    public static AppTheme Resolve(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return AppTheme.System;
        }

        var trimmed = stored.Trim();
        if (string.Equals(trimmed, nameof(AppTheme.System), StringComparison.OrdinalIgnoreCase))
        {
            return AppTheme.System;
        }

        if (string.Equals(trimmed, nameof(AppTheme.Light), StringComparison.OrdinalIgnoreCase))
        {
            return AppTheme.Light;
        }

        if (string.Equals(trimmed, nameof(AppTheme.Dark), StringComparison.OrdinalIgnoreCase))
        {
            return AppTheme.Dark;
        }

        return AppTheme.System;
    }

    public static string ToStorageValue(AppTheme theme) => theme switch
    {
        AppTheme.Light => nameof(AppTheme.Light),
        AppTheme.Dark => nameof(AppTheme.Dark),
        _ => nameof(AppTheme.System),
    };
}

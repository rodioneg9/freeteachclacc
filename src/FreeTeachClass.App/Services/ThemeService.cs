using FreeTeachClass.Application.Services;
using FreeTeachClass.Infrastructure.Storage;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace FreeTeachClass.App;

/// <summary>
/// Applies and persists the requested theme (dark / light / follow system).
/// Multiple UI elements can register via <see cref="ApplyTo"/>; all of them
/// receive theme changes immediately.
/// </summary>
public sealed class ThemeService
{
    private AppTheme _current = AppTheme.System;
    private readonly List<FrameworkElement> _targets = new();

    public AppTheme Current
    {
        get => _current;
        set
        {
            if (_current == value)
            {
                return;
            }

            _current = value;
            Persist(value);
            ApplyToAllTargets();
        }
    }

    /// <summary>Registers a UI element and applies the current theme to it.</summary>
    public void ApplyTo(FrameworkElement element)
    {
        if (!_targets.Contains(element))
        {
            _targets.Add(element);
        }

        ApplyToElement(element, _current);
    }

    /// <summary>Applies the current theme to all previously registered elements.</summary>
    public void RefreshAll()
    {
        ApplyToAllTargets();
    }

    private static void ApplyToElement(FrameworkElement element, AppTheme theme)
    {
        element.RequestedTheme = theme switch
        {
            AppTheme.Light => ElementTheme.Light,
            AppTheme.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default,
        };
    }

    private void ApplyToAllTargets()
    {
        foreach (var target in _targets)
        {
            ApplyToElement(target, _current);
        }
    }

    public void Load()
    {
        _current = ThemePreference.Resolve(UiSettingsStore.Read());
        ApplyToAllTargets();
    }

    private static void Persist(AppTheme theme)
    {
        UiSettingsStore.Write(new Dictionary<string, string>
        {
            ["theme"] = ThemePreference.ToStorageValue(theme),
        });
    }
}

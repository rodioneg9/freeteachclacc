using FreeTeachClass.Application.Services;

namespace FreeTeachClass.Application.Tests;

public sealed class ThemePreferenceTests
{
    [Theory]
    [InlineData("System", AppTheme.System)]
    [InlineData("Light", AppTheme.Light)]
    [InlineData("Dark", AppTheme.Dark)]
    [InlineData("  dark  ", AppTheme.Dark)]
    [InlineData("LIGHT", AppTheme.Light)]
    [InlineData("system", AppTheme.System)]
    public void Resolve_ParsesKnownThemeValues(string stored, AppTheme expected)
    {
        Assert.Equal(expected, ThemePreference.Resolve(stored));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Blue")]
    [InlineData("1")]
    [InlineData("DarkMode")]
    [InlineData("Light,Dark")]
    public void Resolve_InvalidOrMissingValue_FallsBackToSystem(string? stored)
    {
        Assert.Equal(AppTheme.System, ThemePreference.Resolve(stored));
    }

    [Theory]
    [InlineData(AppTheme.System, "System")]
    [InlineData(AppTheme.Light, "Light")]
    [InlineData(AppTheme.Dark, "Dark")]
    public void ToStorageValue_RoundTripsThroughResolve(AppTheme theme, string expected)
    {
        var stored = ThemePreference.ToStorageValue(theme);

        Assert.Equal(expected, stored);
        Assert.Equal(theme, ThemePreference.Resolve(stored));
    }
}

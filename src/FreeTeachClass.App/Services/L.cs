using Microsoft.Windows.ApplicationModel.Resources;

namespace FreeTeachClass.App.Services;

/// <summary>
/// Localization helper over the WinUI resource system (.resw files in
/// Strings\ru, Strings\uk, Strings\en). The language follows the Windows
/// display language; "en" is the fallback. Used from XAML via
/// <c>{x:Bind loc:L.T('Key')}</c> and from code via <see cref="T"/>.
/// </summary>
public static class L
{
    private static readonly ResourceLoader? Loader = CreateLoader();

    private static ResourceLoader? CreateLoader()
    {
        try
        {
            return new ResourceLoader("Resources");
        }
        catch (Exception)
        {
            // Unpackaged edge cases without a deployed .pri: fall back to keys.
            return null;
        }
    }

    /// <summary>Returns the localized string, or the key itself as a last resort.</summary>
    public static string T(string key)
    {
        try
        {
            return Loader?.GetString(key) ?? key;
        }
        catch (Exception)
        {
            return key;
        }
    }

    /// <summary>Localized string with {0}-style placeholders filled in.</summary>
    public static string F(string key, params object[] args)
    {
        try
        {
            return string.Format(T(key), args);
        }
        catch (FormatException)
        {
            return T(key);
        }
    }
}

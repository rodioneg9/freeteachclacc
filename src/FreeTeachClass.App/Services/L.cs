using System.Globalization;
using System.Text;
using Microsoft.Windows.ApplicationModel.Resources;

namespace FreeTeachClass.App.Services;

/// <summary>
/// Localization helper over the WinUI resource system (.resw files in
/// Strings\ru, Strings\uk, Strings\en). The language follows the Windows
/// display language; "en" is the fallback. Used from XAML via
/// <c>{x:Bind loc:L.T('Key')}</c> and from code via <see cref="T"/>.
/// <para>
/// A missing key never leaks the internal identifier into the UI: the last
/// resort is a humanized form of the key ("Nav_UpcomingLessons" →
/// "Upcoming Lessons").
/// </para>
/// </summary>
public static class L
{
    /// <summary>Name of the resource subtree that holds <c>Strings\*\Resources.resw</c>.</summary>
    private const string ResourceMapName = "Resources";

    private static readonly ResourceLoader? Loader = CreateLoader();

    private static ResourceLoader? CreateLoader()
    {
        try
        {
            // The single-argument ResourceLoader constructor expects a .pri
            // *file path*, not a map name — passing "Resources" silently
            // failed and every lookup returned the key. The two-argument
            // form takes the app's default .pri (which MRT Core resolves for
            // packaged and unpackaged apps alike) plus the resource subtree.
            return new ResourceLoader(ResourceLoader.GetDefaultResourceFilePath(), ResourceMapName);
        }
        catch (Exception)
        {
            // No deployed .pri at all: fall back to humanized keys.
            return null;
        }
    }

    /// <summary>Returns the localized string; never returns a raw resource key.</summary>
    public static string T(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        try
        {
            var value = Loader?.GetString(key);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }
        catch (Exception)
        {
            // Missing key or broken resource context — use the fallback.
        }

        return Fallback(key);
    }

    /// <summary>Localized string with {0}-style placeholders filled in.</summary>
    public static string F(string key, params object[] args)
    {
        try
        {
            return string.Format(CultureInfo.CurrentCulture, T(key), args);
        }
        catch (FormatException)
        {
            return T(key);
        }
    }

    /// <summary>
    /// Picks the correct plural resource for the current UI language.
    /// Russian and Ukrainian use the 1 / 2–4 / 5+ rule; English uses
    /// singular for exactly one and plural otherwise.
    /// </summary>
    public static string Plural(int count, string oneKey, string fewKey, string manyKey)
    {
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        if (string.Equals(language, "en", StringComparison.OrdinalIgnoreCase))
        {
            return F(count == 1 ? oneKey : manyKey, count);
        }

        var absolute = Math.Abs(count);
        if (absolute % 100 is >= 11 and <= 14)
        {
            return F(manyKey, count);
        }

        var key = (absolute % 10) switch
        {
            1 => oneKey,
            2 or 3 or 4 => fewKey,
            _ => manyKey,
        };
        return F(key, count);
    }

    /// <summary>
    /// Human-readable last resort for a missing resource: drops the resource
    /// group prefix and splits CamelCase ("Upcoming_WarningYear" →
    /// "Warning Year").
    /// </summary>
    private static string Fallback(string key)
    {
        var text = key;
        var underscore = text.LastIndexOf('_');
        if (underscore >= 0 && underscore < text.Length - 1)
        {
            text = text[(underscore + 1)..];
        }

        var builder = new StringBuilder(text.Length + 8);
        for (var i = 0; i < text.Length; i++)
        {
            var current = text[i];
            if (i > 0
                && char.IsUpper(current)
                && (char.IsLower(text[i - 1]) || char.IsDigit(text[i - 1])))
            {
                builder.Append(' ');
            }

            builder.Append(i == 0 ? char.ToUpperInvariant(current) : current);
        }

        return builder.Length == 0 ? key : builder.ToString();
    }
}

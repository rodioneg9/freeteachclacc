using System.Globalization;
using System.Text;

namespace FreeTeachClass.Application.Localization;

/// <summary>
/// Localization bridge for shared Application/Infrastructure code. The
/// Windows client installs its resource resolver during startup; tests can
/// install their own resolver. When no resolver is installed or the key is
/// missing, a humanized form of the key is returned (never the raw key).
/// </summary>
public static class AppText
{
    private static Func<string, string?>? _resolver;

    /// <summary>Installs the resource lookup used by <see cref="T"/> and <see cref="F"/>.</summary>
    public static void SetResolver(Func<string, string?>? resolver)
    {
        _resolver = resolver;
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
            var value = _resolver?.Invoke(key);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }
        catch (Exception)
        {
            // Missing key or broken resolver — use the fallback.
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

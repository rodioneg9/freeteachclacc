namespace FreeTeachClass.Application.Services;

/// <summary>
/// Validates official Google Classroom web links (the <c>alternateLink</c>
/// returned by the Classroom API) before they are offered to the user or
/// opened. Only HTTPS links on the verified official host are accepted;
/// missing, malformed or unrelated values return <c>null</c> and a URL is
/// never fabricated.
/// </summary>
public static class ClassroomLinkResolver
{
    /// <summary>
    /// Canonical Google Classroom web UI host used by the official
    /// <c>alternateLink</c>. Only this exact host is accepted; subdomains such
    /// as <c>www.classroom.google.com</c> are rejected until observed in a real
    /// API response and explicitly approved.
    /// </summary>
    public const string OfficialHost = "classroom.google.com";

    /// <summary>
    /// Returns a validated absolute HTTPS URI for an official Google Classroom
    /// link, or <c>null</c> when the value is missing, malformed, uses another
    /// scheme, host or port, or contains embedded credentials.
    /// Leading/trailing whitespace is trimmed before parsing; the official
    /// path, query and fragment are preserved.
    /// </summary>
    public static Uri? Resolve(string? link)
    {
        if (string.IsNullOrWhiteSpace(link))
        {
            return null;
        }

        var candidate = link.Trim();
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri))
        {
            return null;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            return null;
        }

        if (!uri.IsDefaultPort)
        {
            return null;
        }

        if (!string.Equals(uri.Host, OfficialHost, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return uri;
    }
}

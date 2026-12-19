namespace FreeTeachClass.Application.Services;

/// <summary>
/// Validates external links that may be opened from materials, submission
/// attachments, lesson invitations and linkified text. Only absolute http(s)
/// links (and optionally mailto) are accepted; no URL is ever fabricated.
/// </summary>
public static class ExternalLinkResolver
{
    /// <summary>
    /// Returns a validated absolute URI for an external link, or <c>null</c>
    /// when the value is missing, malformed or uses a disallowed scheme.
    /// </summary>
    public static Uri? Resolve(string? value, bool allowMailto = true)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri))
        {
            return null;
        }

        if (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return uri;
        }

        if (allowMailto
            && string.Equals(uri.Scheme, Uri.UriSchemeMailto, StringComparison.OrdinalIgnoreCase))
        {
            return uri;
        }

        return null;
    }
}

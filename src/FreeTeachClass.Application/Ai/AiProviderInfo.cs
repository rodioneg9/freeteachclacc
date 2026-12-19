using FreeTeachClass.Application.Localization;

namespace FreeTeachClass.Application.Ai;

/// <summary>How a provider is presented in the settings UI.</summary>
public sealed record AiProviderInfo(
    Domain.Enums.AiProviderKind Kind,
    string NameKey,
    string DefaultModel,
    IReadOnlyList<string> Models,
    string? DefaultBaseUrl,
    string KeyHintKey,
    string? KeyUrl,
    bool SupportsCustomBaseUrl)
{
    /// <summary>Localized provider name.</summary>
    public string Name => AppText.T(NameKey);

    /// <summary>Localized hint explaining where to get the API key.</summary>
    public string KeyHint => AppText.T(KeyHintKey);
}

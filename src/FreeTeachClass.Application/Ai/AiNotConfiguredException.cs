using FreeTeachClass.Application.Localization;

namespace FreeTeachClass.Application.Ai;

/// <summary>Raised when no API key is stored for the selected provider.</summary>
public sealed class AiNotConfiguredException : Exception
{
    public AiNotConfiguredException(string providerName)
        : base(AppText.F("Ai_NotConfigured", providerName))
    {
    }
}

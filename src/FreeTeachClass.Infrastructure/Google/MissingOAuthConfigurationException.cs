using FreeTeachClass.Application.Localization;

namespace FreeTeachClass.Infrastructure.Google;

/// <summary>Thrown when OAuth client credentials are not configured on this machine.</summary>
public sealed class MissingOAuthConfigurationException : Exception
{
    public MissingOAuthConfigurationException()
        : base(AppText.F(
            "Auth_MissingOAuthConfig",
            GoogleOAuthOptions.ClientIdEnvironmentVariable))
    {
    }
}

using System.Net;
using FreeTeachClass.Application.Ai;
using FreeTeachClass.App.Services;
using FreeTeachClass.Infrastructure.Google;
using Google;

namespace FreeTeachClass.App;

/// <summary>
/// Maps technical exceptions to short, human-readable messages in the UI
/// language. Tokens and personal data are never included.
/// </summary>
public static class ErrorMessages
{
    public static string For(Exception exception) => exception switch
    {
        GoogleApiException apiException => ForApiException(apiException),
        AiNotConfiguredException => L.T("Error_AiNotConfigured"),
        AiProviderException aiException => ForAiException(aiException),
        HttpRequestException => L.T("Error_Network"),
        TaskCanceledException => L.T("Error_Timeout"),
        MissingOAuthConfigurationException => L.F(
            "Welcome_NotConfigured",
            GoogleOAuthOptions.ClientIdEnvironmentVariable),
        NotSignedInException => L.T("Error_NotSignedIn"),
        _ => L.T("Error_Unexpected"),
    };

    private static string ForAiException(AiProviderException exception)
    {
        var status = exception.StatusCode;
        return status switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                L.T("Error_AiUnauthorized"),
            HttpStatusCode.NotFound =>
                L.T("Error_AiNotFound"),
            HttpStatusCode.TooManyRequests =>
                L.T("Error_AiRateLimited"),
            HttpStatusCode.BadRequest =>
                L.F("Error_AiBadRequest", exception.Message),
            { } code when (int)code >= 500 =>
                L.T("Error_AiUnavailable"),
            _ => L.F("Error_AiGeneric", exception.Message),
        };
    }

    private static string ForApiException(GoogleApiException exception) =>
        (int)exception.HttpStatusCode switch
        {
            401 => L.T("Error_Google401"),
            403 => L.T("Error_Google403"),
            404 => L.T("Error_Google404"),
            429 => L.T("Error_Google429"),
            >= 500 => L.T("Error_Google5xx"),
            var code => L.F("Error_GoogleGeneric", code),
        };
}

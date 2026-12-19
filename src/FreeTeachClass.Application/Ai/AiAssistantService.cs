using System.Text;
using FreeTeachClass.Application.Localization;
using FreeTeachClass.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace FreeTeachClass.Application.Ai;

/// <summary>
/// Provider-neutral assistant. Loads non-secret settings and the encrypted key,
/// builds a bounded system prompt from the assignment context and delegates the
/// HTTP call to the matching adapter.
/// </summary>
public sealed class AiAssistantService : IAiAssistantService
{
    /// <summary>Keeps prompts (and therefore cost) predictable.</summary>
    private const int MaxSystemPromptChars = 6000;

    private static string BaseSystemPrompt => AppText.T("Ai_SystemPrompt");

    private readonly IReadOnlyDictionary<AiProviderKind, IAiChatClient> _clients;
    private readonly IAiKeyStore _keys;
    private readonly IAiSettingsStore _settings;
    private readonly ILogger<AiAssistantService> _logger;

    public AiAssistantService(
        IEnumerable<IAiChatClient> clients,
        IAiKeyStore keys,
        IAiSettingsStore settings,
        ILogger<AiAssistantService> logger)
    {
        _clients = clients.ToDictionary(client => client.Kind);
        _keys = keys;
        _settings = settings;
        _logger = logger;
    }

    public async Task<AiSettings> LoadSettingsAsync(CancellationToken cancellationToken) =>
        AiProviderCatalog.Normalize(await _settings.LoadAsync(cancellationToken).ConfigureAwait(false));

    public Task SaveSettingsAsync(AiSettings settings, CancellationToken cancellationToken) =>
        _settings.SaveAsync(AiProviderCatalog.Normalize(settings), cancellationToken);

    public Task<bool> HasKeyAsync(AiProviderKind provider, CancellationToken cancellationToken) =>
        _keys.HasKeyAsync(provider, cancellationToken);

    public Task SaveKeyAsync(AiProviderKind provider, string apiKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new ArgumentException(AppText.T("Ai_ErrorEmptyKey"), nameof(apiKey));
        }

        return _keys.SaveKeyAsync(provider, apiKey.Trim(), cancellationToken);
    }

    public Task DeleteKeyAsync(AiProviderKind provider, CancellationToken cancellationToken) =>
        _keys.DeleteKeyAsync(provider, cancellationToken);

    public async Task<AiChatResponse> SendAsync(
        string userMessage,
        IReadOnlyList<AiChatMessage> history,
        AiChatContext? context,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userMessage))
        {
            throw new ArgumentException(AppText.T("Ai_ErrorEmptyMessage"), nameof(userMessage));
        }

        var settings = await LoadSettingsAsync(cancellationToken).ConfigureAwait(false);
        var info = AiProviderCatalog.Get(settings.Provider);
        var client = ResolveClient(settings.Provider);

        var apiKey = await _keys.GetKeyAsync(settings.Provider, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new AiNotConfiguredException(info.Name);
        }

        var messages = history
            .Where(message => !string.IsNullOrWhiteSpace(message.Content))
            .Select(message => new AiChatMessage(
                message.Role == AiChatMessage.AssistantRole ? AiChatMessage.AssistantRole : AiChatMessage.UserRole,
                message.Content))
            .ToList();
        messages.Add(AiChatMessage.User(userMessage));

        var request = new AiChatRequest(
            settings.Model,
            messages,
            BuildSystemPrompt(context),
            settings.Temperature,
            settings.MaxTokens);

        var response = await client
            .CompleteAsync(settings, apiKey, request, cancellationToken)
            .ConfigureAwait(false);

        _logger.LogInformation(
            "AI response: provider={Provider}, model={Model}, inputTokens={InputTokens}, outputTokens={OutputTokens}",
            settings.Provider,
            settings.Model,
            response.InputTokens,
            response.OutputTokens);

        return response;
    }

    public async Task<string> TestAsync(
        AiSettings settings,
        string? apiKey,
        CancellationToken cancellationToken)
    {
        settings = AiProviderCatalog.Normalize(settings);
        var key = string.IsNullOrWhiteSpace(apiKey)
            ? await _keys.GetKeyAsync(settings.Provider, cancellationToken).ConfigureAwait(false)
            : apiKey.Trim();

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new AiNotConfiguredException(AiProviderCatalog.Get(settings.Provider).Name);
        }

        var client = ResolveClient(settings.Provider);
        var request = new AiChatRequest(
            settings.Model,
            [AiChatMessage.User(AppText.T("Ai_TestUserMessage"))],
            AppText.T("Ai_TestSystemPrompt"),
            Temperature: 0,
            MaxTokens: 32);

        var response = await client
            .CompleteAsync(settings, key, request, cancellationToken)
            .ConfigureAwait(false);

        return response.Text;
    }

    private IAiChatClient ResolveClient(AiProviderKind provider) =>
        _clients.TryGetValue(provider, out var client)
            ? client
            : throw new InvalidOperationException(AppText.F("Ai_ErrorProviderNotRegistered", provider));

    private static string BuildSystemPrompt(AiChatContext? context)
    {
        if (context is null)
        {
            return BaseSystemPrompt;
        }

        var builder = new StringBuilder(BaseSystemPrompt);
        builder.AppendLine();
        builder.AppendLine();
        builder.AppendLine(AppText.T("Ai_ContextIntro"));
        builder.AppendLine("<assignment>");
        builder.Append(AppText.T("Ai_ContextTitle"))
            .Append(": ")
            .AppendLine(context.Title);

        if (!string.IsNullOrWhiteSpace(context.CourseName))
        {
            builder.Append(AppText.T("Ai_ContextCourse"))
                .Append(": ")
                .AppendLine(context.CourseName);
        }

        if (!string.IsNullOrWhiteSpace(context.DueText))
        {
            builder.Append(AppText.T("Ai_ContextDue"))
                .Append(": ")
                .AppendLine(context.DueText);
        }

        if (!string.IsNullOrWhiteSpace(context.Description))
        {
            builder.AppendLine(AppText.T("Ai_ContextDescription") + ":");
            builder.AppendLine(context.Description);
        }

        if (context.Materials.Count > 0)
        {
            builder.AppendLine(AppText.T("Ai_ContextMaterials") + ":");
            foreach (var material in context.Materials)
            {
                builder.Append("- ").AppendLine(material);
            }
        }

        builder.AppendLine("</assignment>");

        if (builder.Length > MaxSystemPromptChars)
        {
            builder.Length = MaxSystemPromptChars;
            builder.AppendLine();
            builder.AppendLine(AppText.T("Ai_ContextTruncated"));
        }

        return builder.ToString();
    }
}

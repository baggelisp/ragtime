namespace Ragtime.Api.Ai;

/// <summary>The options with every provider default filled in.</summary>
public sealed record AiSettings(
    AiProvider Provider,
    Uri Endpoint,
    string? ApiKey,
    string ChatModel,
    string EmbeddingModel,
    int MaxOutputTokens,
    int OllamaContextTokens,
    bool SupportsTools)
{
    private static readonly Dictionary<AiProvider, AiProviderDefaults> Defaults = new()
    {
        [AiProvider.Ollama] = new(new Uri("http://localhost:11434"), "llama3.2:3b", "embeddinggemma"),
        [AiProvider.AzureOpenAI] = new(null, "gpt-4o-mini", "text-embedding-3-small"),
        [AiProvider.OpenAICompatible] = new(new Uri("http://localhost:1234/v1"), null, null),
    };

    public static AiSettings From(AiOptions options)
    {
        var defaults = Defaults[options.Provider];

        return new AiSettings(
            options.Provider,
            options.Endpoint ?? defaults.Endpoint ?? throw MissingSetting(options.Provider, nameof(AiOptions.Endpoint)),
            string.IsNullOrWhiteSpace(options.ApiKey) ? null : options.ApiKey,
            DecideModelOrNull(options.ChatModel, defaults.ChatModel)
                ?? throw MissingSetting(options.Provider, nameof(AiOptions.ChatModel)),
            DecideModelOrNull(options.EmbeddingModel, defaults.EmbeddingModel)
                ?? throw MissingSetting(options.Provider, nameof(AiOptions.EmbeddingModel)),
            options.MaxOutputTokens,
            options.OllamaContextTokens,
            options.SupportsTools);
    }

    private static string? DecideModelOrNull(string? configured, string? fallback) =>
        string.IsNullOrWhiteSpace(configured) ? fallback : configured;

    private static InvalidOperationException MissingSetting(AiProvider provider, string setting) =>
        new($"{AiOptions.SectionName}:{setting} is required when {AiOptions.SectionName}:Provider is {provider}.");

    private sealed record AiProviderDefaults(Uri? Endpoint, string? ChatModel, string? EmbeddingModel);
}

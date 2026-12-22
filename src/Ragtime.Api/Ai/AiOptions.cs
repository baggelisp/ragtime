using System.ComponentModel.DataAnnotations;

namespace Ragtime.Api.Ai;

public sealed class AiOptions
{
    public const string SectionName = "Ai";

    public AiProvider Provider { get; set; } = AiProvider.Ollama;

    /// <summary>Base address of the model server. Falls back to the provider's default.</summary>
    public Uri? Endpoint { get; set; }

    /// <summary>Optional. Azure OpenAI uses managed identity without it.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Chat model, or the deployment name on Azure OpenAI.</summary>
    public string? ChatModel { get; set; }

    /// <summary>Embedding model, or the deployment name on Azure OpenAI.</summary>
    public string? EmbeddingModel { get; set; }

    /// <summary>
    /// Whether the chat model can use tools, which agent mode needs. Ollama is asked; this is for the other providers.
    /// </summary>
    public bool SupportsTools { get; set; } = true;

    /// <summary>Hard cap on every completion.</summary>
    [Range(1, 4096)]
    public int MaxOutputTokens { get; set; } = 700;

    /// <summary>Context window requested from Ollama, whose own default can cut off the passages.</summary>
    [Range(2048, 131072)]
    public int OllamaContextTokens { get; set; } = 8192;
}

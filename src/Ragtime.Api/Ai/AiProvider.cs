namespace Ragtime.Api.Ai;

public enum AiProvider
{
    /// <summary>A local or remote Ollama server. Missing models are pulled on startup.</summary>
    Ollama,

    /// <summary>Azure OpenAI through its v1 endpoint, with an API key or managed identity.</summary>
    AzureOpenAI,

    /// <summary>Any server that speaks the OpenAI API: LM Studio, llama.cpp, vLLM, OpenAI itself.</summary>
    OpenAICompatible,
}

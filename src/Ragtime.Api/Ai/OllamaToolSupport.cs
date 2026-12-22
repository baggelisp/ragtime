using OllamaSharp;
using OllamaSharp.Models;

namespace Ragtime.Api.Ai;

/// <summary>Ollama lists what each of its models can do.</summary>
internal sealed class OllamaToolSupport(IOllamaApiClient ollama, AiSettings settings) : IToolSupport
{
    private const string ToolsCapability = "tools";
    private bool? _isSupported;

    public async Task<bool> IsSupportedAsync(CancellationToken cancellationToken)
    {
        if (_isSupported is { } known) return known;

        var model = await ollama.ShowModelAsync(
            new ShowModelRequest { Model = settings.ChatModel },
            cancellationToken);
        var isSupported = model.Capabilities?.Contains(ToolsCapability, StringComparer.OrdinalIgnoreCase) == true;
        _isSupported = isSupported;

        return isSupported;
    }
}

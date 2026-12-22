namespace Ragtime.Api.Ai;

/// <summary>
/// Hosted and OpenAI-compatible servers do not say what a model can do, so the setting does. Most chat models call
/// tools.
/// </summary>
internal sealed class AssumedToolSupport(AiSettings settings) : IToolSupport
{
    public Task<bool> IsSupportedAsync(CancellationToken cancellationToken) => Task.FromResult(settings.SupportsTools);
}

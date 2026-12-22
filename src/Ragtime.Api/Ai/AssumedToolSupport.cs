namespace Ragtime.Api.Ai;

/// <summary>Hosted providers do not say what a model can do, and their chat models call tools.</summary>
internal sealed class AssumedToolSupport : IToolSupport
{
    public Task<bool> IsSupportedAsync(CancellationToken cancellationToken) => Task.FromResult(true);
}

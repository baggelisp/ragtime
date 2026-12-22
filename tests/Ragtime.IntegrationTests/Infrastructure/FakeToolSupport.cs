using Ragtime.Api.Ai;

namespace Ragtime.IntegrationTests.Infrastructure;

public sealed class FakeToolSupport : IToolSupport
{
    public bool IsSupported { get; set; } = true;

    public Task<bool> IsSupportedAsync(CancellationToken cancellationToken) => Task.FromResult(IsSupported);
}

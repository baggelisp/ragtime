namespace Ragtime.Api.Ai;

/// <summary>Hosted models need no download, so they are ready as soon as the app starts.</summary>
internal sealed class HostedModelReadiness(AiReadiness readiness) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        readiness.MarkReady();

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

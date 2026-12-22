using OllamaSharp;

namespace Ragtime.Api.Ai;

/// <summary>Pulls the configured models when the Ollama server does not have them yet.</summary>
internal sealed partial class OllamaModelProvisioner(
    IOllamaApiClient ollama,
    AiSettings settings,
    AiReadiness readiness,
    ILogger<OllamaModelProvisioner> logger) : BackgroundService
{
    private const string DefaultTag = ":latest";
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PullMissingModelsAsync(stoppingToken);
                readiness.MarkReady();
                return;
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                LogProvisioningFailed(exception, settings.Endpoint);
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }

    private async Task PullMissingModelsAsync(CancellationToken cancellationToken)
    {
        var localModels = await ollama.ListLocalModelsAsync(cancellationToken);
        var localNames = localModels.Select(model => WithTag(model.Name)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        string[] requiredModels = [settings.EmbeddingModel, settings.ChatModel];
        foreach (var model in requiredModels.Where(model => !localNames.Contains(WithTag(model))))
        {
            LogPullStarted(model);
            await PullAsync(model, cancellationToken);
            LogPullFinished(model);
        }
    }

    private async Task PullAsync(string model, CancellationToken cancellationToken)
    {
        // The pull runs only while its progress is being read.
        await foreach (var _ in ollama.PullModelAsync(model, cancellationToken)) { }
    }

    private static string WithTag(string model) => model.Contains(':') ? model : model + DefaultTag;

    [LoggerMessage(LogLevel.Information, "Downloading {Model}. This happens once and can take a few minutes.")]
    private partial void LogPullStarted(string model);

    [LoggerMessage(LogLevel.Information, "{Model} is ready.")]
    private partial void LogPullFinished(string model);

    [LoggerMessage(LogLevel.Warning, "Could not prepare the models on {Endpoint}. Trying again.")]
    private partial void LogProvisioningFailed(Exception exception, Uri endpoint);
}

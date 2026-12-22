using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Ai;
using Ragtime.Api.Data;
using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Documents;

/// <summary>
/// Seeds the samples, then ingests one document at a time. Unfinished documents are picked up at the start and every
/// minute after it, so one whose ingestion could not be recorded is not stuck until the next start.
/// </summary>
internal sealed partial class IngestionWorker(
    IServiceScopeFactory scopeFactory,
    IngestionQueue queue,
    AiReadiness readiness,
    SampleSeedingSignal seeding,
    TimeProvider timeProvider,
    ILogger<IngestionWorker> logger) : BackgroundService
{
    private static readonly TimeSpan RequeueInterval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var requeueTimer = new PeriodicTimer(RequeueInterval, timeProvider);

        // Seeding needs no model, so the samples show up while the models are still downloading.
        await SeedSamplesAsync(stoppingToken);
        seeding.MarkCompleted();

        await Task.WhenAll(RequeueAsync(requeueTimer, stoppingToken), ConsumeAsync(stoppingToken));
    }

    private async Task RequeueAsync(PeriodicTimer timer, CancellationToken cancellationToken)
    {
        do
        {
            await EnqueueUnfinishedAsync(cancellationToken);
        }
        while (await timer.WaitForNextTickAsync(cancellationToken));
    }

    private async Task ConsumeAsync(CancellationToken cancellationToken)
    {
        await readiness.WaitAsync(cancellationToken);

        await foreach (var documentId in queue.ReadAllAsync(cancellationToken))
        {
            await IngestAsync(documentId, cancellationToken);
            queue.Complete(documentId);
        }
    }

    private async Task SeedSamplesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<SampleSeeder>().SeedAsync(cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogSeedingFailed(exception);
        }
    }

    private async Task EnqueueUnfinishedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var unfinished = await scope.ServiceProvider.GetRequiredService<RagtimeDbContext>().Documents
                .Where(document => document.Status == DocumentStatus.Processing)
                .OrderBy(document => document.CreatedAt)
                .Select(document => document.Id)
                .ToListAsync(cancellationToken);

            foreach (var documentId in unfinished) queue.Enqueue(documentId);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogResumeFailed(exception);
        }
    }

    private async Task IngestAsync(Guid documentId, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DocumentIngestor>()
                .IngestAsync(documentId, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogIngestionFailed(exception, documentId);
            await MarkFailedAsync(documentId, cancellationToken);
        }
    }

    private async Task MarkFailedAsync(Guid documentId, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DocumentIngestor>()
                .MarkFailedAsync(documentId, DocumentFailureCodes.IngestionFailed, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // It stays in processing and is queued again within a minute.
            LogIngestionFailed(exception, documentId);
        }
    }

    [LoggerMessage(LogLevel.Error, "Could not seed the sample documents.")]
    private partial void LogSeedingFailed(Exception exception);

    [LoggerMessage(LogLevel.Error, "Could not resume the unfinished documents.")]
    private partial void LogResumeFailed(Exception exception);

    [LoggerMessage(LogLevel.Error, "Ingesting document {DocumentId} failed.")]
    private partial void LogIngestionFailed(Exception exception, Guid documentId);
}

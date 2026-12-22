using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Ragtime.Api.Collections;
using Ragtime.Api.Conversations;
using Ragtime.Api.Data;

namespace Ragtime.Api.Documents;

/// <summary>
/// Deletes uploads and conversations past their retention, and the collections that leaves empty. The database
/// removes content, chunks and messages along with them.
/// </summary>
internal sealed partial class ExpiredDocumentCleanup(
    IServiceScopeFactory scopeFactory,
    IOptions<DocumentsOptions> options,
    TimeProvider timeProvider,
    ILogger<ExpiredDocumentCleanup> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);
        do
        {
            await DeleteExpiredAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task DeleteExpiredAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var oldestKept = timeProvider.GetUtcNow() - options.Value.Retention;

            var database = scope.ServiceProvider.GetRequiredService<RagtimeDbContext>();

            await database.Conversations
                .Where(conversation => conversation.CreatedAt < oldestKept)
                .ExecuteDeleteAsync(cancellationToken);
            var expired = database.Documents
                .Where(document => document.SessionId != null && document.CreatedAt < oldestKept);
            var sessionIds = await expired
                .Select(document => document.SessionId!.Value)
                .Distinct()
                .ToListAsync(cancellationToken);
            await expired.ExecuteDeleteAsync(cancellationToken);
            foreach (var sessionId in sessionIds)
            {
                await CitationPreviews.DropDeletedAsync(database, sessionId, cancellationToken);
            }
            await scope.ServiceProvider.GetRequiredService<CollectionStore>()
                .DeleteEmptyAsync(oldestKept, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogCleanupFailed(exception);
        }
    }

    [LoggerMessage(LogLevel.Error, "Could not delete what is past its retention.")]
    private partial void LogCleanupFailed(Exception exception);
}

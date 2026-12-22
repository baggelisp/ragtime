using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Ragtime.Api.Data;

namespace Ragtime.Api.Documents;

/// <summary>Deletes uploads past their retention. The database removes their content and chunks with them.</summary>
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

            await scope.ServiceProvider.GetRequiredService<RagtimeDbContext>().Documents
                .Where(document => document.SessionId != null && document.CreatedAt < oldestKept)
                .ExecuteDeleteAsync(cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogCleanupFailed(exception);
        }
    }

    [LoggerMessage(LogLevel.Error, "Could not delete the expired documents.")]
    private partial void LogCleanupFailed(Exception exception);
}

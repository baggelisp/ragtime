using Microsoft.EntityFrameworkCore;

namespace Ragtime.Api.Data;

internal static class SessionLockExtensions
{
    private const string LockPrefix = "documents:";
    private const int LockTimeoutMilliseconds = 10_000;

    /// <summary>
    /// Runs the work in a transaction that holds a database lock on the documents and collections of one session, so
    /// that parallel requests cannot pass a limit together or use what another one is deleting. The work must cope
    /// with running again after a transient error.
    /// </summary>
    public static Task<TResult> WithDocumentLockAsync<TResult>(
        this RagtimeDbContext database,
        Guid sessionId,
        Func<CancellationToken, Task<TResult>> work,
        CancellationToken cancellationToken) =>
        database.Database.CreateExecutionStrategy().ExecuteAsync(
            async token =>
            {
                database.ChangeTracker.Clear();
                await using var transaction = await database.Database.BeginTransactionAsync(token);
                var resource = $"{LockPrefix}{sessionId:N}";
                await database.Database.ExecuteSqlAsync(
                    $"""
                    DECLARE @result int;
                    EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                        @LockTimeout = {LockTimeoutMilliseconds};
                    IF @result < 0 THROW 50000, 'Could not lock the session.', 1;
                    """,
                    token);

                var result = await work(token);
                await transaction.CommitAsync(token);

                return result;
            },
            cancellationToken);
}

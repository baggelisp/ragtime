using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Chat;
using Ragtime.Api.Data;
using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Conversations;

/// <summary>Reads what a follow-up needs and stores finished exchanges within the limits.</summary>
public sealed partial class ConversationStore(
    RagtimeDbContext database,
    TimeProvider timeProvider,
    ILogger<ConversationStore> logger)
{
    private const string LockPrefix = "conversations:";
    private const int LockTimeoutMilliseconds = 10_000;

    /// <summary>Null when the session has no such conversation.</summary>
    public async Task<ConversationHistory?> FindHistoryOrNullAsync(
        Guid conversationId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var found = await database.Conversations
            .AsNoTracking()
            .Where(conversation => conversation.Id == conversationId && conversation.SessionId == sessionId)
            .Select(conversation => new
            {
                conversation.Messages.Count,
                Newest = conversation.Messages
                    .OrderByDescending(message => message.Index)
                    .Take(ConversationLimits.HistoryExchanges)
                    .Select(message => new PastExchange(message.Question, message.Answer))
                    .ToList(),
            })
            .SingleOrDefaultAsync(cancellationToken);

        return found is null ? null : new ConversationHistory(found.Count, [.. Enumerable.Reverse(found.Newest)]);
    }

    /// <summary>
    /// The id of the conversation that now holds the exchange. Null when it was not stored: the conversation was
    /// deleted or filled up while the answer was written, or the database failed.
    /// </summary>
    public async Task<Guid?> SaveOrNullAsync(FinishedExchange exchange, CancellationToken cancellationToken)
    {
        // Chosen here, so that a retry recognises what an earlier attempt committed.
        var messageId = Guid.CreateVersion7();
        var conversationId = exchange.ConversationId ?? Guid.CreateVersion7();

        try
        {
            var isStored = await database.Database.CreateExecutionStrategy().ExecuteAsync(
                token => TrySaveAsync(exchange, conversationId, messageId, token),
                cancellationToken);

            return isStored ? conversationId : null;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogSaveFailed(exception);

            return null;
        }
    }

    /// <summary>
    /// Runs under a database lock per session, so that two tabs cannot take the same place in a conversation or
    /// pass a limit together.
    /// </summary>
    private async Task<bool> TrySaveAsync(
        FinishedExchange exchange,
        Guid conversationId,
        Guid messageId,
        CancellationToken cancellationToken)
    {
        database.ChangeTracker.Clear();
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        await LockSessionAsync(exchange.SessionId, cancellationToken);

        if (await database.Messages.AnyAsync(message => message.Id == messageId, cancellationToken)) return true;

        var now = timeProvider.GetUtcNow();
        var index = 0;
        if (exchange.ConversationId is null)
        {
            await MakeRoomAsync(exchange.SessionId, cancellationToken);
            database.Conversations.Add(new Conversation
            {
                Id = conversationId,
                SessionId = exchange.SessionId,
                Title = TextCut.ToLength(exchange.Question, Conversation.TitleMaxLength),
                CreatedAt = now,
                UpdatedAt = now,
            });
        }
        else
        {
            // Updating first locks the row, so a delete has to wait until the message is in and takes it along.
            var updated = await database.Conversations
                .Where(conversation => conversation.Id == conversationId
                    && conversation.SessionId == exchange.SessionId)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(conversation => conversation.UpdatedAt, now),
                    cancellationToken);
            if (updated == 0) return false;

            index = await database.Messages.CountAsync(
                message => message.ConversationId == conversationId,
                cancellationToken);
            if (index >= ConversationLimits.MaxExchanges) return false;
        }

        database.Messages.Add(new Message
        {
            Id = messageId,
            ConversationId = conversationId,
            Index = index,
            Question = exchange.Question,
            Answer = exchange.Answer,
            Citations = JsonSerializer.Serialize(exchange.Citations, JsonSerializerOptions.Web),
            CreatedAt = now,
        });
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    /// <summary>Drops the longest untouched conversations, so that one more fits.</summary>
    private Task MakeRoomAsync(Guid sessionId, CancellationToken cancellationToken) =>
        database.Conversations
            .Where(conversation => conversation.SessionId == sessionId)
            .OrderByDescending(conversation => conversation.UpdatedAt)
            .Skip(ConversationLimits.MaxConversationsPerSession - 1)
            .ExecuteDeleteAsync(cancellationToken);

    private Task LockSessionAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var resource = $"{LockPrefix}{sessionId:N}";

        return database.Database.ExecuteSqlAsync(
            $"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockTimeout = {LockTimeoutMilliseconds};
            IF @result < 0 THROW 50000, 'Could not lock the session.', 1;
            """,
            cancellationToken);
    }

    // The exchange is left out on purpose: what visitors ask does not belong in the logs.
    [LoggerMessage(LogLevel.Error, "Could not store an exchange.")]
    private partial void LogSaveFailed(Exception exception);
}

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Data;
using Ragtime.Api.Sessions;

namespace Ragtime.Api.Conversations;

public static class ConversationEndpoints
{
    public static IEndpointRouteBuilder MapConversationEndpoints(this IEndpointRouteBuilder routes)
    {
        var conversations = routes.MapGroup("/api/conversations").WithTags("Conversations");

        conversations.MapGet("/", ListConversationsAsync);
        conversations.MapGet("/{id:guid}", GetConversationAsync);
        conversations.MapDelete("/{id:guid}", DeleteConversationAsync);

        return routes;
    }

    private static async Task<Ok<List<ConversationSummary>>> ListConversationsAsync(
        RagtimeDbContext database,
        IVisitorSession session,
        CancellationToken cancellationToken)
    {
        var sessionId = session.Id;
        var conversations = await database.Conversations
            .AsNoTracking()
            .Where(conversation => conversation.SessionId == sessionId)
            .OrderByDescending(conversation => conversation.UpdatedAt)
            .Select(conversation => new ConversationSummary(
                conversation.Id,
                conversation.Title,
                conversation.UpdatedAt))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(conversations);
    }

    private static async Task<Results<Ok<ConversationResponse>, ProblemHttpResult>> GetConversationAsync(
        Guid id,
        RagtimeDbContext database,
        IVisitorSession session,
        CancellationToken cancellationToken)
    {
        var sessionId = session.Id;
        var conversation = await database.Conversations
            .AsNoTracking()
            .Include(candidate => candidate.Messages.OrderBy(message => message.Index))
            .SingleOrDefaultAsync(
                candidate => candidate.Id == id && candidate.SessionId == sessionId,
                cancellationToken);

        if (conversation is null) return ConversationProblems.NotFound();

        var citations = await CitationPreviews.ReadAsync(
            database,
            [.. conversation.Messages.Select(message => message.Citations)],
            cancellationToken);
        var exchanges = conversation.Messages.Zip(
            citations,
            (message, cited) => new ExchangeResponse(message.Id, message.Question, message.Answer, cited));

        return TypedResults.Ok(new ConversationResponse(conversation.Id, conversation.Title, [.. exchanges]));
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteConversationAsync(
        Guid id,
        RagtimeDbContext database,
        IVisitorSession session,
        CancellationToken cancellationToken)
    {
        var sessionId = session.Id;
        var deleted = await database.Conversations
            .Where(conversation => conversation.Id == id && conversation.SessionId == sessionId)
            .ExecuteDeleteAsync(cancellationToken);

        return deleted == 0 ? ConversationProblems.NotFound() : TypedResults.NoContent();
    }
}

using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using Ragtime.Api.Agent;
using Ragtime.Api.Ai;
using Ragtime.Api.Collections;
using Ragtime.Api.Conversations;
using Ragtime.Api.Http;
using Ragtime.Api.Sessions;

namespace Ragtime.Api.Chat;

public static class ChatEndpoints
{
    private const int QuestionMaxLength = 1000;
    private const int PassageCount = 5;
    private const int MaxCollectionIds = 20;
    private const int MaxBodyBytes = 16 * 1024;

    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder routes)
    {
        // The question limit is applied by the handler: an agent turn that is refused must not count against it.
        routes.MapPost("/api/chat", AskAsync)
            .WithTags("Chat");

        return routes;
    }

    /// <summary>Answers a question from the closest passages, streamed as server-sent events.</summary>
    private static async Task<Results<ServerSentEventsResult<object>, ProblemHttpResult>> AskAsync(
        HttpRequest httpRequest,
        IVisitorSession session,
        AiReadiness readiness,
        ConversationStore conversations,
        PassageSearch passageSearch,
        AnswerStream answerStream,
        AgentStarter agent,
        AddressBudgets budgets,
        CancellationToken cancellationToken)
    {
        var (request, bodyProblem) = await ReadRequestAsync(httpRequest, cancellationToken);
        var context = httpRequest.HttpContext;
        if (request?.Mode == ChatModes.Agent && agent.FindRefusalOrNull(context) is { } refusal) return refusal;

        using var lease = budgets.Questions.Acquire(
            RateLimitExtensions.DecideClientKey(context.Connection.RemoteIpAddress));
        if (!lease.IsAcquired) return RateLimitExtensions.CreateRejection(context, lease);

        if (bodyProblem is not null) return bodyProblem;

        var question = request?.Question?.Trim();

        if (string.IsNullOrEmpty(question)) return ChatProblems.QuestionMissing();

        if (question.Length > QuestionMaxLength) return ChatProblems.QuestionTooLong(QuestionMaxLength);

        if (request!.Mode is not (null or ChatModes.Answer or ChatModes.Agent)) return ChatProblems.ModeInvalid();

        if (request!.CollectionIds?.Length > MaxCollectionIds)
        {
            return CollectionProblems.TooManyChosen(MaxCollectionIds);
        }

        if (!readiness.IsReady) return ChatProblems.ModelPreparing();

        IReadOnlyList<PastExchange> history = [];
        if (request.ConversationId is { } conversationId)
        {
            var found = await conversations.FindHistoryOrNullAsync(conversationId, session.Id, cancellationToken);
            if (found is null) return ConversationProblems.NotFound();

            if (found.ExchangeCount >= ConversationLimits.MaxExchanges) return ConversationProblems.Full();

            history = found.Recent;
        }

        if (request.Mode == ChatModes.Agent)
        {
            var scope = new PassageQuery(question, session.Id, PassageCount) { CollectionIds = request.CollectionIds };

            return await agent.StartAsync(
                context,
                new AgentRequest(scope, request.ConversationId, history),
                cancellationToken);
        }

        // A follow-up like "and for whom?" only finds its passages together with the question before it.
        var searchText = history is [.., var previous] ? $"{previous.Question}\n{question}" : question;

        IReadOnlyList<Passage> passages;
        try
        {
            passages = await passageSearch.FindAsync(
                new PassageQuery(searchText, session.Id, PassageCount) { CollectionIds = request.CollectionIds },
                cancellationToken);
        }
        catch (ModelUnavailableException)
        {
            return ChatProblems.ModelUnavailable();
        }

        if (passages.Count == 0) return ChatProblems.NoDocuments();

        var answer = await answerStream.StartAsync(
            new AnswerRequest(session.Id, request.ConversationId, question, history, passages),
            cancellationToken);

        return answer is null ? ChatProblems.ModelUnavailable() : TypedResults.ServerSentEvents(answer);
    }

    /// <summary>
    /// Reads the body by hand, so that it is bounded and broken JSON has a code. An empty or unreadable body is a
    /// request without a question.
    /// </summary>
    private static async Task<(ChatRequest? Request, ProblemHttpResult? Problem)> ReadRequestAsync(
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        // One byte more than allowed shows that there is too much, with or without a Content-Length.
        var buffer = new byte[MaxBodyBytes + 1];
        var length = request.ContentLength > MaxBodyBytes
            ? buffer.Length
            : await request.Body.ReadAtLeastAsync(buffer, buffer.Length, false, cancellationToken);

        if (length > MaxBodyBytes)
        {
            return (null, ChatProblems.BodyTooLarge());
        }

        if (length == 0) return (null, null);

        if (!request.HasJsonContentType())
        {
            return (null, TypedResults.Problem(statusCode: StatusCodes.Status415UnsupportedMediaType));
        }

        try
        {
            using var body = new MemoryStream(buffer, 0, length);
            var parsed = await JsonSerializer.DeserializeAsync<ChatRequest>(
                body,
                JsonSerializerOptions.Web,
                cancellationToken);

            return (parsed, null);
        }
        catch (JsonException)
        {
            return (null, null);
        }
    }
}

using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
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
    private const string QuestionMissingCode = "question_missing";
    private const string QuestionTooLongCode = "question_too_long";
    private const string NoDocumentsCode = "no_documents";
    private const string ModelPreparingCode = "model_preparing";
    private const string ModelUnavailableCode = "model_unavailable";
    private const int MaxBodyBytes = 16 * 1024;

    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/chat", AskAsync)
            .RequireRateLimiting(RateLimitPolicies.Questions)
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
        CancellationToken cancellationToken)
    {
        var (request, bodyProblem) = await ReadRequestAsync(httpRequest, cancellationToken);
        if (bodyProblem is not null) return bodyProblem;

        var question = request?.Question?.Trim();

        if (string.IsNullOrEmpty(question))
        {
            return ApiProblem.Create(StatusCodes.Status400BadRequest, QuestionMissingCode, "Ask a question.");
        }

        if (question.Length > QuestionMaxLength)
        {
            return ApiProblem.Create(
                StatusCodes.Status400BadRequest,
                QuestionTooLongCode,
                $"A question can have at most {QuestionMaxLength} characters.");
        }

        if (request!.CollectionIds?.Length > MaxCollectionIds)
        {
            return CollectionProblems.TooManyChosen(MaxCollectionIds);
        }

        if (!readiness.IsReady)
        {
            return ApiProblem.Create(
                StatusCodes.Status503ServiceUnavailable,
                ModelPreparingCode,
                "The model is still being prepared.");
        }

        IReadOnlyList<PastExchange> history = [];
        if (request.ConversationId is { } conversationId)
        {
            var found = await conversations.FindHistoryOrNullAsync(conversationId, session.Id, cancellationToken);
            if (found is null) return ConversationProblems.NotFound();

            if (found.ExchangeCount >= ConversationLimits.MaxExchanges) return ConversationProblems.Full();

            history = found.Recent;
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
            return ModelUnavailable();
        }

        if (passages.Count == 0)
        {
            return ApiProblem.Create(StatusCodes.Status409Conflict, NoDocumentsCode, "No document is ready yet.");
        }

        var answer = await answerStream.StartAsync(
            new AnswerRequest(session.Id, request.ConversationId, question, history, passages),
            cancellationToken);

        return answer is null ? ModelUnavailable() : TypedResults.ServerSentEvents(answer);
    }

    private static ProblemHttpResult ModelUnavailable() => ApiProblem.Create(
        StatusCodes.Status502BadGateway,
        ModelUnavailableCode,
        "The model cannot be reached. Try again later.");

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
            return (null, ApiProblem.Create(
                StatusCodes.Status413PayloadTooLarge,
                QuestionTooLongCode,
                "The request is too large."));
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

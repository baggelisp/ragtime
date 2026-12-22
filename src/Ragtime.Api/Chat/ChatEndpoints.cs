using Microsoft.AspNetCore.Http.HttpResults;
using Ragtime.Api.Ai;
using Ragtime.Api.Http;
using Ragtime.Api.Sessions;

namespace Ragtime.Api.Chat;

public static class ChatEndpoints
{
    private const int QuestionMaxLength = 1000;
    private const int PassageCount = 5;
    private const string QuestionMissingCode = "question_missing";
    private const string QuestionTooLongCode = "question_too_long";
    private const string NoDocumentsCode = "no_documents";
    private const string ModelPreparingCode = "model_preparing";

    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/chat", AskAsync)
            .RequireRateLimiting(RateLimitPolicies.Questions)
            .WithTags("Chat");

        return routes;
    }

    /// <summary>Answers a question from the closest passages, streamed as server-sent events.</summary>
    private static async Task<Results<ServerSentEventsResult<object>, ProblemHttpResult>> AskAsync(
        ChatRequest? request,
        IVisitorSession session,
        AiReadiness readiness,
        PassageSearch passageSearch,
        AnswerStream answerStream,
        CancellationToken cancellationToken)
    {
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

        if (!readiness.IsReady)
        {
            return ApiProblem.Create(
                StatusCodes.Status503ServiceUnavailable,
                ModelPreparingCode,
                "The model is still being prepared.");
        }

        var passages = await passageSearch.FindAsync(
            new PassageQuery(question, session.Id, PassageCount),
            cancellationToken);

        if (passages.Count == 0)
        {
            return ApiProblem.Create(StatusCodes.Status409Conflict, NoDocumentsCode, "No document is ready yet.");
        }

        return TypedResults.ServerSentEvents(answerStream.StreamAsync(question, passages, cancellationToken));
    }
}

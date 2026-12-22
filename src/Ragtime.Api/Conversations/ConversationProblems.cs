using Microsoft.AspNetCore.Http.HttpResults;
using Ragtime.Api.Http;

namespace Ragtime.Api.Conversations;

internal static class ConversationProblems
{
    private const string NotFoundCode = "conversation_not_found";
    private const string FullCode = "conversation_full";

    public static ProblemHttpResult NotFound() =>
        ApiProblem.Create(StatusCodes.Status404NotFound, NotFoundCode, "There is no such conversation.");

    public static ProblemHttpResult Full() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        FullCode,
        "This conversation is full. Start a new one.");
}

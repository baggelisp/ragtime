using Microsoft.AspNetCore.Http.HttpResults;
using Ragtime.Api.Http;

namespace Ragtime.Api.Chat;

internal static class ChatProblems
{
    private const string QuestionMissingCode = "question_missing";
    private const string QuestionTooLongCode = "question_too_long";
    private const string ModeInvalidCode = "mode_invalid";
    private const string NoDocumentsCode = "no_documents";
    private const string ModelPreparingCode = "model_preparing";
    private const string ModelUnavailableCode = "model_unavailable";

    public static ProblemHttpResult QuestionMissing() =>
        ApiProblem.Create(StatusCodes.Status400BadRequest, QuestionMissingCode, "Ask a question.");

    public static ProblemHttpResult QuestionTooLong(int maxLength) => ApiProblem.Create(
        StatusCodes.Status400BadRequest,
        QuestionTooLongCode,
        $"A question can have at most {maxLength} characters.");

    public static ProblemHttpResult BodyTooLarge() => ApiProblem.Create(
        StatusCodes.Status413PayloadTooLarge,
        QuestionTooLongCode,
        "The request is too large.");

    public static ProblemHttpResult ModeInvalid() => ApiProblem.Create(
        StatusCodes.Status400BadRequest,
        ModeInvalidCode,
        $"The mode is '{ChatModes.Answer}' or '{ChatModes.Agent}'.");

    public static ProblemHttpResult NoDocuments() =>
        ApiProblem.Create(StatusCodes.Status409Conflict, NoDocumentsCode, "No document is ready yet.");

    public static ProblemHttpResult ModelPreparing() => ApiProblem.Create(
        StatusCodes.Status503ServiceUnavailable,
        ModelPreparingCode,
        "The model is still being prepared.");

    public static ProblemHttpResult ModelUnavailable() => ApiProblem.Create(
        StatusCodes.Status502BadGateway,
        ModelUnavailableCode,
        "The model cannot be reached. Try again later.");
}

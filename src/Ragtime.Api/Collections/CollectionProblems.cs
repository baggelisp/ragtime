using Microsoft.AspNetCore.Http.HttpResults;
using Ragtime.Api.Data.Entities;
using Ragtime.Api.Http;

namespace Ragtime.Api.Collections;

internal static class CollectionProblems
{
    private const string NotFoundCode = "collection_not_found";
    private const string NameTakenCode = "collection_name_taken";
    private const string NameInvalidCode = "collection_name_invalid";
    private const string TooManyCode = "too_many_collections";
    private const string SampleReadOnlyCode = "sample_read_only";

    public static ProblemHttpResult NotFound() =>
        ApiProblem.Create(StatusCodes.Status404NotFound, NotFoundCode, "There is no such collection.");

    public static ProblemHttpResult NameTaken() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        NameTakenCode,
        "There is already a collection with this name.");

    public static ProblemHttpResult NameInvalid() => ApiProblem.Create(
        StatusCodes.Status400BadRequest,
        NameInvalidCode,
        $"A name has 1 to {Collection.NameMaxLength} characters on one line.");

    public static ProblemHttpResult TooMany() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        TooManyCode,
        "Delete a collection before creating another one.");

    public static ProblemHttpResult TooManyChosen(int most) => ApiProblem.Create(
        StatusCodes.Status400BadRequest,
        TooManyCode,
        $"A question can name at most {most} collections.");

    public static ProblemHttpResult SampleReadOnly() =>
        ApiProblem.Create(StatusCodes.Status403Forbidden, SampleReadOnlyCode, "Samples cannot be changed.");
}

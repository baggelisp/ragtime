using Microsoft.AspNetCore.Http.HttpResults;
using Ragtime.Api.Http;

namespace Ragtime.Api.Documents;

internal static class DocumentProblems
{
    public static ProblemHttpResult FileMissing() =>
        ApiProblem.Create(StatusCodes.Status400BadRequest, "file_missing", "Send one file in the field 'file'.");

    public static ProblemHttpResult FileEmpty() =>
        ApiProblem.Create(StatusCodes.Status400BadRequest, "file_empty", "The file is empty.");

    public static ProblemHttpResult FileTypeNotSupported() => ApiProblem.Create(
        StatusCodes.Status400BadRequest,
        "file_type_not_supported",
        "Only PDF, DOCX, Markdown and text files whose content matches the extension are accepted.");

    public static ProblemHttpResult FileTooLarge() =>
        ApiProblem.Create(StatusCodes.Status413PayloadTooLarge, "file_too_large", "The file is too large.");

    public static ProblemHttpResult TooManyFiles() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        "too_many_files",
        "Delete a document before uploading another one.");

    public static ProblemHttpResult DocumentNotFound() =>
        ApiProblem.Create(StatusCodes.Status404NotFound, "document_not_found", "There is no such document.");

    public static ProblemHttpResult SampleReadOnly() =>
        ApiProblem.Create(StatusCodes.Status403Forbidden, "sample_read_only", "Samples cannot be changed.");

    public static ProblemHttpResult PassageNotFound() =>
        ApiProblem.Create(StatusCodes.Status404NotFound, "passage_not_found", "There is no such passage.");
}

using Microsoft.AspNetCore.Http.HttpResults;
using Ragtime.Api.Http;

namespace Ragtime.Api.Documents;

internal static class DocumentProblems
{
    private const string FileMissingCode = "file_missing";
    private const string FileEmptyCode = "file_empty";
    private const string FileTypeNotSupportedCode = "file_type_not_supported";
    private const string FileTooLargeCode = "file_too_large";
    private const string TooManyFilesCode = "too_many_files";
    private const string DocumentNotFoundCode = "document_not_found";
    private const string SampleReadOnlyCode = "sample_read_only";
    private const string PassageNotFoundCode = "passage_not_found";

    public static ProblemHttpResult FileMissing() =>
        ApiProblem.Create(StatusCodes.Status400BadRequest, FileMissingCode, "Send one file in the field 'file'.");

    public static ProblemHttpResult FileEmpty() =>
        ApiProblem.Create(StatusCodes.Status400BadRequest, FileEmptyCode, "The file is empty.");

    public static ProblemHttpResult FileTypeNotSupported() => ApiProblem.Create(
        StatusCodes.Status400BadRequest,
        FileTypeNotSupportedCode,
        "Only PDF, DOCX, Markdown and text files whose content matches the extension are accepted.");

    public static ProblemHttpResult FileTooLarge() =>
        ApiProblem.Create(StatusCodes.Status413PayloadTooLarge, FileTooLargeCode, "The file is too large.");

    public static ProblemHttpResult TooManyFiles() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        TooManyFilesCode,
        "Delete a document before uploading another one.");

    public static ProblemHttpResult DocumentNotFound() =>
        ApiProblem.Create(StatusCodes.Status404NotFound, DocumentNotFoundCode, "There is no such document.");

    public static ProblemHttpResult SampleReadOnly() =>
        ApiProblem.Create(StatusCodes.Status403Forbidden, SampleReadOnlyCode, "Samples cannot be changed.");

    public static ProblemHttpResult PassageNotFound() =>
        ApiProblem.Create(StatusCodes.Status404NotFound, PassageNotFoundCode, "There is no such passage.");
}

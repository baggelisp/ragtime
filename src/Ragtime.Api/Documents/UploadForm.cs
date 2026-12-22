using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Ragtime.Api.Documents;

/// <summary>Reads the uploaded file, refusing a body that is larger than one file can be.</summary>
internal static class UploadForm
{
    private const string FieldName = "file";

    // Room for the multipart boundaries and headers around the file.
    private const int EnvelopeBytes = 64 * 1024;

    public static async Task<(IFormFile? File, ProblemHttpResult? Problem)> ReadFileAsync(
        HttpRequest request,
        DocumentsOptions options,
        CancellationToken cancellationToken)
    {
        var maxBodyBytes = (long)options.MaxFileBytes + EnvelopeBytes;
        if (request.ContentLength > maxBodyBytes) return (null, DocumentProblems.FileTooLarge());

        // Without a Content-Length, Kestrel stops reading at this size.
        var bodySize = request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (bodySize is { IsReadOnly: false }) bodySize.MaxRequestBodySize = maxBodyBytes;

        if (!request.HasFormContentType) return (null, DocumentProblems.FileMissing());

        try
        {
            var form = await request.ReadFormAsync(
                new FormOptions { MultipartBodyLengthLimit = maxBodyBytes },
                cancellationToken);
            var file = form.Files.GetFile(FieldName);

            return file is null ? (null, DocumentProblems.FileMissing()) : (file, null);
        }
        catch (BadHttpRequestException exception) when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return (null, DocumentProblems.FileTooLarge());
        }
        catch (InvalidDataException)
        {
            // A form limit was exceeded.
            return (null, DocumentProblems.FileTooLarge());
        }
        catch (IOException)
        {
            // The multipart body ends too early or is otherwise broken.
            return (null, DocumentProblems.FileMissing());
        }
    }
}

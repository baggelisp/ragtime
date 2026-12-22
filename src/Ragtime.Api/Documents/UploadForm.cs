using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Ragtime.Api.Documents;

/// <summary>Reads the uploaded file, refusing a body that is larger than one file can be.</summary>
internal static class UploadForm
{
    private const string FieldName = "file";
    private const string CollectionFieldName = "collectionId";

    // Room for the multipart boundaries and headers around the file.
    private const int EnvelopeBytes = 64 * 1024;

    public static async Task<(IFormFile? File, string? CollectionId, ProblemHttpResult? Problem)> ReadFileAsync(
        HttpRequest request,
        DocumentsOptions options,
        CancellationToken cancellationToken)
    {
        var maxBodyBytes = (long)options.MaxFileBytes + EnvelopeBytes;
        if (request.ContentLength > maxBodyBytes) return (null, null, DocumentProblems.FileTooLarge());

        // Without a Content-Length, Kestrel stops reading at this size.
        var bodySize = request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (bodySize is { IsReadOnly: false }) bodySize.MaxRequestBodySize = maxBodyBytes;

        if (!request.HasFormContentType) return (null, null, DocumentProblems.FileMissing());

        try
        {
            var form = await request.ReadFormAsync(
                new FormOptions { MultipartBodyLengthLimit = maxBodyBytes },
                cancellationToken);
            var file = form.Files.GetFile(FieldName);

            if (file is null) return (null, null, DocumentProblems.FileMissing());

            var collectionId = form[CollectionFieldName].ToString();

            return (file, collectionId.Length == 0 ? null : collectionId, null);
        }
        catch (BadHttpRequestException exception) when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return (null, null, DocumentProblems.FileTooLarge());
        }
        catch (InvalidDataException)
        {
            // A form limit was exceeded.
            return (null, null, DocumentProblems.FileTooLarge());
        }
        catch (IOException)
        {
            // The multipart body ends too early or is otherwise broken.
            return (null, null, DocumentProblems.FileMissing());
        }
    }
}

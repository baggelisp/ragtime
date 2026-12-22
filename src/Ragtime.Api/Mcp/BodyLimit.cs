using Ragtime.Api.Http;

namespace Ragtime.Api.Mcp;

/// <summary>Tool arguments are a few words and ids, so a large body is refused before it is parsed.</summary>
internal static class BodyLimit
{
    private const int MaxBytes = 64 * 1024;
    private const string RefusedCode = "request_too_large";

    public static async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        // One byte more than allowed shows that there is too much, with or without a Content-Length.
        var buffer = new byte[MaxBytes + 1];
        var length = context.Request.ContentLength > MaxBytes
            ? buffer.Length
            : await context.Request.Body.ReadAtLeastAsync(buffer, buffer.Length, false, context.RequestAborted);
        if (length > MaxBytes)
        {
            await ApiProblem
                .Create(StatusCodes.Status413PayloadTooLarge, RefusedCode, "The request is too large.")
                .ExecuteAsync(context);
            return;
        }

        using var body = new MemoryStream(buffer, 0, length, writable: false);
        context.Request.Body = body;
        await next(context);
    }
}

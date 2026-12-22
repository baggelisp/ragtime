using Microsoft.Net.Http.Headers;
using Ragtime.Api.Http;

namespace Ragtime.Api.Mcp;

/// <summary>
/// Stops web pages from calling the server, also through DNS rebinding. A browser always names the page's origin, and
/// only a page served by this machine is accepted. Other clients send no Origin.
/// </summary>
internal static class OriginCheck
{
    private const string RefusedCode = "origin_not_allowed";

    public static Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (!context.Request.Headers.TryGetValue(HeaderNames.Origin, out var origin) || IsLocal(origin.ToString()))
        {
            return next(context);
        }

        return ApiProblem
            .Create(StatusCodes.Status403Forbidden, RefusedCode, "This origin may not use the MCP server.")
            .ExecuteAsync(context);
    }

    private static bool IsLocal(string origin) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && uri.IsLoopback;
}

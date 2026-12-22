using System.Net;
using Ragtime.Api.Http;

namespace Ragtime.Api.Mcp;

/// <summary>Lets only this machine reach a server that shows every visitor's documents.</summary>
internal static class LocalClientCheck
{
    private const string RefusedCode = "client_not_allowed";

    public static Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        // There is no address when the connection is not a network one.
        var address = context.Connection.RemoteIpAddress;
        if (address is null || IPAddress.IsLoopback(address)) return next(context);

        return ApiProblem
            .Create(StatusCodes.Status403Forbidden, RefusedCode, "The MCP server only serves this machine.")
            .ExecuteAsync(context);
    }
}

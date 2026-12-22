using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Ragtime.Api.Http;

namespace Ragtime.Api.Mcp;

public static class McpExtensions
{
    private const string Path = "/mcp";
    internal const string LimitedMessage = "rate_limited: too many tool calls. Try again later.";

    public static IHostApplicationBuilder AddRagtimeMcp(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<McpOptions>()
            .BindConfiguration(McpOptions.SectionName)
            .Validate(
                options => Enum.IsDefined(options.Scope),
                $"{McpOptions.SectionName}:{nameof(McpOptions.Scope)} is not a known scope.")
            .Validate<IOptions<RateLimitOptions>>(
                (options, limits) => options.Scope != McpScope.AllDocuments || limits.Value.TrustedProxies == 0,
                $"{McpOptions.SectionName}:{nameof(McpOptions.Scope)} cannot be {nameof(McpScope.AllDocuments)} behind "
                + "a proxy: the app is public there, and anyone could read every visitor's documents.")
            .Validate<IHostEnvironment>(
                (options, environment) => options.Scope != McpScope.AllDocuments || environment.IsDevelopment(),
                $"{McpOptions.SectionName}:{nameof(McpOptions.Scope)} can be {nameof(McpScope.AllDocuments)} in the "
                + $"{Environments.Development} environment only.")
            .ValidateOnStart();

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<ToolCallLimiter>();
        builder.Services.AddMcpServer()
            .WithHttpTransport(transport => transport.Stateless = true)
            .WithTools<DocumentTools>()
            .WithRequestFilters(filters => filters.AddCallToolFilter(LimitToolCalls));

        return builder;
    }

    public static IEndpointRouteBuilder MapMcpEndpoints(this WebApplication app)
    {
        var scope = app.Services.GetRequiredService<IOptions<McpOptions>>().Value.Scope;
        app.UseWhen(
            context => context.Request.Path.StartsWithSegments(Path),
            branch =>
            {
                if (scope == McpScope.AllDocuments) branch.Use(LocalClientCheck.InvokeAsync);
                branch.Use(OriginCheck.InvokeAsync);
                branch.Use(BodyLimit.InvokeAsync);
            });
        app.MapMcp(Path);
        // A stateless server has no event stream and no session to end. Without this the front end would answer a GET.
        app.MapMethods(
                Path,
                [HttpMethods.Get, HttpMethods.Delete],
                () => TypedResults.StatusCode(StatusCodes.Status405MethodNotAllowed))
            .ExcludeFromDescription();

        return app;
    }

    private static McpRequestHandler<CallToolRequestParams, CallToolResult> LimitToolCalls(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        (request, cancellationToken) =>
        {
            if (request.Services!.GetRequiredService<ToolCallLimiter>().IsCallAllowed())
            {
                return next(request, cancellationToken);
            }

            return ValueTask.FromResult(new CallToolResult
            {
                IsError = true,
                Content = [new TextContentBlock { Text = LimitedMessage }],
            });
        };
}

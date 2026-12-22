using Microsoft.Net.Http.Headers;

namespace Ragtime.Api.Http;

/// <summary>
/// Refuses API requests that another site makes the visitor's browser send, including "same-site" ones: the public
/// host shares its parent domain with strangers' apps.
/// </summary>
public static class CrossSiteRequestExtensions
{
    private const string ApiPath = "/api";
    private const string FetchSiteHeader = "Sec-Fetch-Site";
    private const string RefusedCode = "cross_site_request";
    private static readonly string[] AllowedFetchSites = ["same-origin", "none"];

    public static IApplicationBuilder UseCrossSiteRequestBlocking(this IApplicationBuilder app)
    {
        // The development server of the front end passes requests on under the address of the API.
        var acceptsLoopbackOrigins = app.ApplicationServices.GetRequiredService<IHostEnvironment>().IsDevelopment();

        return app.UseWhen(
            context => context.Request.Path.StartsWithSegments(ApiPath)
                && !IsFromThisSite(context.Request, acceptsLoopbackOrigins),
            branch => branch.Run(context => ApiProblem
                .Create(StatusCodes.Status403Forbidden, RefusedCode, "Other websites cannot use this API.")
                .ExecuteAsync(context)));
    }

    private static bool IsFromThisSite(HttpRequest request, bool acceptsLoopbackOrigins)
    {
        var fetchSite = request.Headers[FetchSiteHeader].ToString();
        if (fetchSite.Length > 0) return AllowedFetchSites.Contains(fetchSite, StringComparer.OrdinalIgnoreCase);

        // Older browsers and other clients. A browser names the origin of every request that changes something.
        var method = request.Method;
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method)) return true;

        if (!request.Headers.TryGetValue(HeaderNames.Origin, out var origin)) return true;

        // Only the host is compared: a proxy that ends TLS may leave the scheme as http here.
        return Uri.TryCreate(origin.ToString(), UriKind.Absolute, out var uri)
            && (uri.Authority.Equals(request.Host.Value, StringComparison.OrdinalIgnoreCase)
                || (acceptsLoopbackOrigins && uri.IsLoopback));
    }
}

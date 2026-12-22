namespace Ragtime.Api.Http;

/// <summary>
/// Refuses API requests that another website makes the visitor's browser send. Such a request arrives without the
/// SameSite cookie, so answering it would hand the browser a new session, or store a document in one.
/// </summary>
public static class CrossSiteRequestExtensions
{
    private const string ApiPath = "/api";
    private const string FetchSiteHeader = "Sec-Fetch-Site";
    private const string CrossSite = "cross-site";
    private const string RefusedCode = "cross_site_request";

    public static IApplicationBuilder UseCrossSiteRequestBlocking(this IApplicationBuilder app) =>
        app.UseWhen(
            context => context.Request.Path.StartsWithSegments(ApiPath)
                && string.Equals(context.Request.Headers[FetchSiteHeader], CrossSite, StringComparison.OrdinalIgnoreCase),
            branch => branch.Run(context => ApiProblem
                .Create(StatusCodes.Status403Forbidden, RefusedCode, "Other websites cannot use this API.")
                .ExecuteAsync(context)));
}

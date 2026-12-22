namespace Ragtime.Api.Sessions;

public static class VisitorSessionExtensions
{
    private const string ApiPath = "/api";

    public static IServiceCollection AddVisitorSession(this IServiceCollection services) =>
        services
            .AddScoped<VisitorSession>()
            .AddScoped<IVisitorSession>(provider => provider.GetRequiredService<VisitorSession>());

    public static IApplicationBuilder UseVisitorSession(this IApplicationBuilder app) =>
        app.UseWhen(
            context => context.Request.Path.StartsWithSegments(ApiPath),
            branch => branch.UseMiddleware<VisitorSessionMiddleware>());
}

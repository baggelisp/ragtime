namespace Ragtime.Api.Sessions;

/// <summary>Gives every visitor a random, unguessable id in a cookie that scripts cannot read.</summary>
internal sealed class VisitorSessionMiddleware(RequestDelegate next)
{
    private const string CookieName = "ragtime_session";

    // The public host shares its parent domain with strangers' apps, which could plant a cookie for it. A browser
    // accepts a name with this prefix only from the host itself, so none of theirs is read.
    private const string SecureCookieName = "__Host-ragtime_session";
    private const string IdFormat = "N";

    // Longer than the data is kept, so that nothing outlives the cookie that can reach it.
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    public async Task InvokeAsync(HttpContext context, VisitorSession session)
    {
        session.Id = DecideSessionId(context);

        await next(context);
    }

    private static Guid DecideSessionId(HttpContext context)
    {
        var name = context.Request.IsHttps ? SecureCookieName : CookieName;
        if (Guid.TryParseExact(context.Request.Cookies[name], IdFormat, out var existingId)) return existingId;

        // Guid.NewGuid has 122 random bits from a cryptographic source.
        var newId = Guid.NewGuid();
        context.Response.Cookies.Append(name, newId.ToString(IdFormat), new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            MaxAge = Lifetime,
            Path = "/",
            SameSite = SameSiteMode.Strict,
            Secure = context.Request.IsHttps,
        });

        return newId;
    }
}

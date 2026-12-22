namespace Ragtime.Api.Sessions;

/// <summary>Gives every visitor a random, unguessable id in a cookie that scripts cannot read.</summary>
internal sealed class VisitorSessionMiddleware(RequestDelegate next)
{
    public const string CookieName = "ragtime_session";
    private const string IdFormat = "N";

    // Longer than the data is kept, because a conversation lives on for a day after each question.
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    public async Task InvokeAsync(HttpContext context, VisitorSession session)
    {
        session.Id = DecideSessionId(context);

        await next(context);
    }

    private static Guid DecideSessionId(HttpContext context)
    {
        if (Guid.TryParseExact(context.Request.Cookies[CookieName], IdFormat, out var existingId)) return existingId;

        // Guid.NewGuid has 122 random bits from a cryptographic source.
        var newId = Guid.NewGuid();
        context.Response.Cookies.Append(CookieName, newId.ToString(IdFormat), new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            MaxAge = Lifetime,
            SameSite = SameSiteMode.Strict,
            Secure = context.Request.IsHttps,
        });

        return newId;
    }
}

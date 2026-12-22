using System.Net;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Sessions;

public sealed class VisitorSessionTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string SetCookie = "Set-Cookie";
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Gives_a_new_visitor_a_protected_cookie_and_keeps_it()
    {
        using var visitor = _application.CreateClient();

        using var first = await visitor.GetAsync("/api/model", TestContext.Current.CancellationToken);
        using var second = await visitor.GetAsync("/api/model", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var cookie = Assert.Single(first.Headers.GetValues(SetCookie));
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.False(second.Headers.Contains(SetCookie));
    }

    [Fact]
    public async Task Is_healthy_once_the_database_is_migrated()
    {
        using var visitor = _application.CreateClient();

        using var response = await visitor.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

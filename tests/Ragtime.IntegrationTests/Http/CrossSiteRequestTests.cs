using System.Net;
using System.Text;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Http;

public sealed class CrossSiteRequestTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string FetchSiteHeader = "Sec-Fetch-Site";
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Theory]
    [InlineData("GET", "/api/documents")]
    [InlineData("POST", "/api/documents")]
    [InlineData("POST", "/api/chat")]
    [InlineData("DELETE", "/api/documents/0198f0a0-0000-7000-8000-000000000000")]
    public async Task Refuses_another_website_before_a_session_exists(string method, string path)
    {
        using var client = _application.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
        };
        request.Headers.Add(FetchSiteHeader, "cross-site");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("cross_site_request", await ChatScenario.ReadProblemCodeAsync(response));
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Theory]
    [InlineData("same-origin")]
    [InlineData("same-site")]
    [InlineData("none")]
    [InlineData(null)]
    public async Task Serves_everyone_else(string? fetchSite)
    {
        using var client = _application.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/documents");
        if (fetchSite is not null) request.Headers.Add(FetchSiteHeader, fetchSite);

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

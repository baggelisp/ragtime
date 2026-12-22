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

    // Every app on the shared domain of the host counts as the same site.
    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Refuses_a_sibling_host(string method)
    {
        using var client = _application.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), "/api/documents");
        request.Headers.Add(FetchSiteHeader, "same-site");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    // Older browsers send no Sec-Fetch-Site, but name the origin of anything that changes something.
    [Theory]
    [InlineData("POST", "https://other.example.com", "Production", HttpStatusCode.Forbidden)]
    [InlineData("DELETE", "https://other.example.com", "Production", HttpStatusCode.Forbidden)]
    [InlineData("POST", "null", "Production", HttpStatusCode.Forbidden)]
    [InlineData("POST", "http://localhost:6000", "Production", HttpStatusCode.Forbidden)]
    [InlineData("POST", "http://localhost", "Production", HttpStatusCode.BadRequest)]
    // TLS ends at the proxy, so only the host can be compared.
    [InlineData("POST", "https://localhost", "Production", HttpStatusCode.BadRequest)]
    [InlineData("POST", null, "Production", HttpStatusCode.BadRequest)]
    // The development server of the front end passes requests on under the address of the API.
    [InlineData("POST", "http://localhost:5173", "Development", HttpStatusCode.BadRequest)]
    [InlineData("POST", "https://other.example.com", "Development", HttpStatusCode.Forbidden)]
    public async Task Checks_the_origin_when_the_browser_does_not_say_where_it_comes_from(
        string method,
        string? origin,
        string environment,
        HttpStatusCode expected)
    {
        await using var application = new RagtimeApplication(
            sqlServer,
            new Dictionary<string, string?> { ["environment"] = environment });
        using var client = application.CreateClient();
        var path = method == "DELETE" ? "/api/documents/0198f0a0-0000-7000-8000-000000000000" : "/api/chat";
        using var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
        };
        if (origin is not null) request.Headers.Add("Origin", origin);

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Reads_without_a_fetch_site_need_no_matching_origin()
    {
        using var client = _application.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/documents");
        request.Headers.Add("Origin", "https://other.example.com");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

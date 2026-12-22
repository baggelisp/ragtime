using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Ragtime.IntegrationTests.Http;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Sessions;

/// <summary>Over HTTPS, a cookie name that no sibling host can set.</summary>
public sealed class SecureCookieTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string SetCookie = "Set-Cookie";
    private const string HostCookie = "__Host-ragtime_session=";
    private static readonly WebApplicationFactoryClientOptions Https =
        new() { BaseAddress = new Uri("https://localhost") };

    private readonly RagtimeApplication _application = new(
        sqlServer,
        new Dictionary<string, string?> { ["RateLimits:TrustedProxies"] = "1" });

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Gives_a_host_bound_cookie_and_keeps_it()
    {
        using var visitor = _application.CreateClient(Https);

        using var first = await visitor.GetAsync("/api/model", TestContext.Current.CancellationToken);
        using var second = await visitor.GetAsync("/api/model", TestContext.Current.CancellationToken);

        var cookie = Assert.Single(first.Headers.GetValues(SetCookie));
        Assert.StartsWith(HostCookie, cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("path=/;", cookie);
        Assert.DoesNotContain("domain=", cookie);
        Assert.False(second.Headers.Contains(SetCookie));
    }

    // Another host of the same parent domain can plant this one.
    [Fact]
    public async Task Ignores_the_unprefixed_cookie()
    {
        using var client = _application.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = Https.BaseAddress,
            HandleCookies = false,
        });
        var planted = Guid.NewGuid().ToString("N");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/model");
        request.Headers.Add("Cookie", $"ragtime_session={planted}");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        var cookie = Assert.Single(response.Headers.GetValues(SetCookie));
        Assert.StartsWith(HostCookie, cookie);
        Assert.DoesNotContain(planted, cookie);
    }

    [Fact]
    public async Task Knows_that_the_proxy_in_front_received_https()
    {
        await using var behindProxy = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<IStartupFilter>(new ProxyConnection())));
        using var client = behindProxy.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/model");
        request.Headers.Add("X-Forwarded-Proto", "https");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith(HostCookie, Assert.Single(response.Headers.GetValues(SetCookie)));
    }
}

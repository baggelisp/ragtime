using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Http;

public sealed class QuestionRateLimitTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const int Limit = 2;
    private const string Proxy = "10.0.0.1";
    private const string Visitor = "203.0.113.7";
    private readonly RagtimeApplication _application = new(sqlServer, new Dictionary<string, string?>
    {
        ["RateLimits:QuestionsPerHour"] = Limit.ToString(),
        ["RateLimits:TrustedProxies"] = "1",
    });

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Refuses_questions_over_the_limit()
    {
        using var client = _application.CreateClient();
        await UseUpLimitAsync(client, _ => null);

        using var response = await ChatScenario.AskAsync(client, null);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("rate_limited", await ChatScenario.ReadProblemCodeAsync(response));
    }

    [Fact(Skip = "SlidingWindowRateLimiter reports no RetryAfter, so Http/RateLimitExtensions needs a fallback.")]
    public async Task Says_when_to_retry()
    {
        using var client = _application.CreateClient();
        await UseUpLimitAsync(client, _ => null);

        using var response = await ChatScenario.AskAsync(client, null);

        Assert.True(response.Headers.RetryAfter?.Delta > TimeSpan.Zero);
    }

    [Fact]
    public async Task A_forged_forwarded_address_does_not_reset_the_limit()
    {
        await using var behindProxy = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<IStartupFilter>(new ProxyConnection())));
        using var client = behindProxy.CreateClient();
        // The visitor writes the first entry; the trusted proxy appends the address it really saw.
        await UseUpLimitAsync(client, attempt => $"198.51.100.{attempt}, {Visitor}");

        using var forged = await AskFromAsync(client, $"198.51.100.200, {Visitor}");
        using var neighbour = await AskFromAsync(client, "203.0.113.8");

        Assert.Equal(HttpStatusCode.TooManyRequests, forged.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, neighbour.StatusCode);
    }

    // A request without a question costs a permit and no model call.
    private static async Task UseUpLimitAsync(HttpClient client, Func<int, string?> forwardedFor)
    {
        foreach (var attempt in Enumerable.Range(1, Limit))
        {
            using var response = await AskFromAsync(client, forwardedFor(attempt));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    private static async Task<HttpResponseMessage> AskFromAsync(HttpClient client, string? forwardedFor)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
        };
        if (forwardedFor is not null) request.Headers.Add("X-Forwarded-For", forwardedFor);

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>The test server has no network, so this plays the address of the reverse proxy.</summary>
    private sealed class ProxyConnection : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(Proxy);

                return nextMiddleware(context);
            });
            next(app);
        };
    }
}

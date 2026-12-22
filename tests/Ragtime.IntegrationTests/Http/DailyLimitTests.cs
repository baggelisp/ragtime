using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Documents;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Http;

public sealed class DailyLimitTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly RagtimeApplication _application = new(sqlServer, new Dictionary<string, string?>
    {
        ["RateLimits:QuestionsPerHour"] = "1",
        ["RateLimits:QuestionsPerDayTotal"] = "2",
        ["RateLimits:UploadsPerDayTotal"] = "1",
        ["RateLimits:TrustedProxies"] = "1",
    });

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Caps_the_questions_of_all_clients_together_without_counting_the_refused_ones()
    {
        await using var behindProxy = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<IStartupFilter>(new ProxyConnection())));
        using var client = behindProxy.CreateClient();

        using var first = await AskFromAsync(client, "203.0.113.1");
        using var overOwnLimit = await AskFromAsync(client, "203.0.113.1");
        using var second = await AskFromAsync(client, "203.0.113.2");
        using var overTotal = await AskFromAsync(client, "203.0.113.3");

        // A request without a question costs a permit and no model call.
        Assert.Equal(HttpStatusCode.BadRequest, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, overOwnLimit.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, overTotal.StatusCode);
        Assert.Equal("rate_limited", await ChatScenario.ReadProblemCodeAsync(overTotal));
        Assert.True(overTotal.Headers.RetryAfter?.Delta > TimeSpan.Zero);
    }

    [Fact]
    public async Task Caps_the_uploads_of_all_clients_together()
    {
        using var first = _application.CreateClient();
        using var second = _application.CreateClient();
        await first.UploadDocumentAsync("first.txt", "Some notes.");

        using var response = await second.UploadAsync("second.txt", "More notes.");

        await response.AssertProblemAsync(HttpStatusCode.TooManyRequests, "rate_limited");
    }

    private static async Task<HttpResponseMessage> AskFromAsync(HttpClient client, string address)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("X-Forwarded-For", address);

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}

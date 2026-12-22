using System.Net;
using System.Text;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ragtime.Api.Ai;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Chat;

public sealed class ChatProblemTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"question\":\"   \"}")]
    [InlineData("")]
    public async Task Refuses_a_missing_question(string body)
    {
        using var visitor = _application.CreateClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        using var response = await visitor.PostAsync("/api/chat", content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("question_missing", await ChatScenario.ReadProblemCodeAsync(response));
    }

    [Fact]
    public async Task Refuses_a_question_over_1000_characters()
    {
        using var visitor = _application.CreateClient();

        using var response = await ChatScenario.AskAsync(visitor, new string('a', 1001));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("question_too_long", await ChatScenario.ReadProblemCodeAsync(response));
    }

    [Fact]
    public async Task Refuses_a_question_when_the_visitor_has_nothing_to_search()
    {
        var (visitor, _) = await ChatScenario.CreateVisitorAsync(_application);
        await ChatScenario.StoreDocumentAsync(
            _application,
            new StoredDocument("stranger.pdf", Guid.NewGuid(), "Something."));

        using var response = await ChatScenario.AskAsync(visitor, new string('a', 1000));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("no_documents", await ChatScenario.ReadProblemCodeAsync(response));
        Assert.Empty(_application.ChatClient.Requests);
    }

    [Fact]
    public async Task Refuses_a_question_while_the_model_is_still_downloading()
    {
        await using var downloading = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.Remove(services.Single(service => service.ServiceType == typeof(IHostedService)
                && service.ImplementationType == typeof(HostedModelReadiness)))));
        using var visitor = downloading.CreateClient();

        using var response = await ChatScenario.AskAsync(visitor, "Ready?");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("model_preparing", await ChatScenario.ReadProblemCodeAsync(response));
    }
}

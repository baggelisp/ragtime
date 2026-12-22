using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Conversations;

public sealed class ConversationStorageFailureTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Stores_nothing_when_the_model_fails_midway()
    {
        using var visitor = await CreateVisitorAsync(_application.CreateClient);
        _application.ChatClient.Failure = new InvalidOperationException("The model broke.");

        using var response = await ChatScenario.AskAsync(visitor, "Will it break?");
        var events = await ChatScenario.ReadEventsAsync(response);

        Assert.Equal("error", events[^1].Name);
        Assert.Equal(0, await CountConversationsAsync());
    }

    [Fact]
    public async Task Stores_nothing_when_the_visitor_leaves()
    {
        using var model = new GatedChatClient(1);
        await using var gated = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<IChatClient>(model)));
        using var visitor = await CreateVisitorAsync(gated.CreateClient);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
        {
            Content = JsonContent.Create(new { question = "Still there?" }),
        };

        using (await visitor.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            TestContext.Current.CancellationToken))
        {
        }

        model.Open();
        await Task.Delay(TimeSpan.FromMilliseconds(500), TestContext.Current.CancellationToken);
        Assert.Equal(0, await CountConversationsAsync());
    }

    [Fact]
    public async Task Finishes_the_answer_when_the_conversation_is_deleted_meanwhile()
    {
        using var model = new GatedChatClient(1);
        using var log = new ErrorLog();
        await using var gated = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IChatClient>(model);
            services.AddSingleton<ILoggerProvider>(log);
        }));
        var visitor = await ChatScenario.CreateVisitorAsync(gated.CreateClient);
        await StoreSampleAsync();
        var id = await ConversationScenario.StoreAsync(_application, new StoredConversation(visitor.SessionId));

        var asking = ChatScenario.AskAsync(visitor.Client, "And then?", id);
        await model.AllStarted;
        using var deletion = await visitor.Client.DeleteAsync(
            $"/api/conversations/{id}",
            TestContext.Current.CancellationToken);
        model.Open();
        using var response = await asking;

        Assert.Null(await ConversationScenario.ReadConversationIdAsync(response));
        Assert.Equal(0, await CountConversationsAsync());
        Assert.Empty(log.Messages);
    }

    [Fact]
    public async Task Finishes_the_answer_without_an_id_when_storing_fails()
    {
        using var log = new ErrorLog();
        await using var application = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<ILoggerProvider>(log)));
        using var visitor = await CreateVisitorAsync(application.CreateClient);
        await _application.QueryDatabaseAsync(database => database.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER RefuseMessages ON Messages AFTER INSERT AS THROW 50001, 'The disk is full.', 1;",
            TestContext.Current.CancellationToken));
        _application.ChatClient.Answer = "Yes [1].";

        using var response = await ChatScenario.AskAsync(visitor, "A secret question?");
        var events = await ChatScenario.ReadEventsAsync(response);

        Assert.Equal(["token", "token", "citation", "done"], events.Select(item => item.Name));
        Assert.Equal(System.Text.Json.JsonValueKind.Null, events[^1].Data.GetProperty("conversationId").ValueKind);
        Assert.Equal(0, await CountConversationsAsync());
        var message = Assert.Single(log.Messages);
        Assert.Contains("The disk is full.", message);
        Assert.DoesNotContain("secret", message);
    }

    private async Task<HttpClient> CreateVisitorAsync(Func<HttpClient> createClient)
    {
        // The host has to be running first: it would otherwise remove the sample while it starts.
        var visitor = createClient();
        await StoreSampleAsync();

        return visitor;
    }

    private Task<Guid> StoreSampleAsync() =>
        ChatScenario.StoreDocumentAsync(_application, new StoredDocument("sample.pdf", null, "A sample."));

    private Task<int> CountConversationsAsync() =>
        _application.QueryDatabaseAsync(database => database.Conversations.CountAsync());
}

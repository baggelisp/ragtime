using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Infrastructure;
using static Ragtime.IntegrationTests.Agent.AgentScenario;

namespace Ragtime.IntegrationTests.Agent;

/// <summary>Leaving, or running out of time, while a tool or a summary is working.</summary>
public sealed class AgentInterruptionTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private readonly RagtimeApplication _application = new(sqlServer);
    private readonly TaskCompletionSource _working = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool> _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Theory]
    [InlineData(Search)]
    [InlineData(Summarize)]
    public async Task Cancels_the_work_without_logging_an_error_when_the_visitor_leaves(string tool)
    {
        using var log = new ErrorLog();
        await using var application = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<ILoggerProvider>(log)));
        using var visitor = application.CreateClient();
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("sample.pdf", null, "A sample."));
        HoldIn(tool);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
        {
            Content = System.Net.Http.Json.JsonContent.Create(new { question = "A sample?", mode = "agent" }),
        };

        using (var response = await visitor.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            TestContext.Current.CancellationToken))
        {
            await _working.Task.WaitAsync(Patience, TestContext.Current.CancellationToken);
        }

        Assert.True(await _finished.Task.WaitAsync(Patience, TestContext.Current.CancellationToken));
        await Task.Delay(TimeSpan.FromMilliseconds(200), TestContext.Current.CancellationToken);
        Assert.Empty(log.Messages);
    }

    [Theory]
    [InlineData(Search)]
    [InlineData(Summarize)]
    public async Task Stops_the_work_at_the_time_limit(string tool)
    {
        var visitor = _application.CreateClient();
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("sample.pdf", null, "A sample."));
        HoldIn(tool);

        var reading = EventsAsync(visitor, "Slow?");
        await _working.Task.WaitAsync(Patience, TestContext.Current.CancellationToken);
        _application.Time.Advance(TimeSpan.FromMinutes(5));
        var events = await reading.WaitAsync(Patience, TestContext.Current.CancellationToken);

        Assert.True(await _finished.Task.WaitAsync(Patience, TestContext.Current.CancellationToken));
        Assert.Equal("agent_limit_reached", events[^1].Data.GetProperty("code").GetString());
        Assert.Equal(0, await _application.QueryDatabaseAsync(database => database.Conversations.CountAsync()));
    }

    /// <summary>Makes the search's embedding, or the summary's model call, last until it is cancelled.</summary>
    private void HoldIn(string tool)
    {
        if (tool == Search)
        {
            _application.ChatClient.Script = Replies([Call(Search, ("query", "a sample"))], [Text("Done.")]);
            _application.EmbeddingGenerator.Hold = HangAsync;

            return;
        }

        _application.ChatClient.Script = async (_, options, cancellationToken) =>
        {
            if (options?.Tools is { Count: > 0 }) return [Call(Summarize, ("documentId", "sample.pdf"))];

            await HangAsync(cancellationToken);

            return [];
        };
    }

    private async Task HangAsync(CancellationToken cancellationToken)
    {
        try
        {
            _working.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        finally
        {
            _finished.TrySetResult(cancellationToken.IsCancellationRequested);
        }
    }
}

using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Ragtime.Api.Data.Entities;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Chat;

public sealed class ChatStreamTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string Question = "When does the law apply?";
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Streams_tokens_then_the_used_citations_then_done()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        var longText = "the law does apply " + new string('x', 400);
        var documentId = await ChatScenario.StoreDocumentAsync(
            _application,
            new StoredDocument("act.pdf", sessionId, "When does the law apply? In 2026.", longText, "Bananas."));
        _application.ChatClient.Answer = "It applies in 2026 [2] and [1][2] [9].";

        using var response = await ChatScenario.AskAsync(visitor, Question);
        var events = await ChatScenario.ReadEventsAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
        var tokens = events.TakeWhile(item => item.Name == "token").ToList();
        Assert.Equal(
            _application.ChatClient.Answer,
            string.Concat(tokens.Select(item => item.Data.GetProperty("text").GetString())));
        Assert.Equal(["citation", "citation", "done"], events.Skip(tokens.Count).Select(item => item.Name));

        var citation = events[tokens.Count].Data;
        Assert.Equal(2, citation.GetProperty("index").GetInt32());
        Assert.Equal(documentId, citation.GetProperty("documentId").GetGuid());
        Assert.Equal("act.pdf", citation.GetProperty("documentName").GetString());
        Assert.NotEqual(Guid.Empty, citation.GetProperty("chunkId").GetGuid());
        Assert.Equal(longText[..299] + "…", citation.GetProperty("preview").GetString());
        Assert.Equal(1, events[tokens.Count + 1].Data.GetProperty("index").GetInt32());

        var usage = events[^1].Data.GetProperty("usage");
        Assert.Equal(FakeChatClient.PromptTokens, usage.GetProperty("promptTokens").GetInt32());
        Assert.Equal(FakeChatClient.CompletionTokens, usage.GetProperty("completionTokens").GetInt32());
    }

    [Fact]
    public async Task Corrects_a_number_that_points_at_another_passage_than_the_quoted_one()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        const string quoted = "The law does apply to every provider in the union from 2026.";
        await ChatScenario.StoreDocumentAsync(
            _application,
            new StoredDocument("act.pdf", sessionId, "When does the law apply?", quoted));
        _application.ChatClient.Answer = "The law does apply to every provider in the union [1].";

        using var response = await ChatScenario.AskAsync(visitor, Question);
        var events = await ChatScenario.ReadEventsAsync(response);

        var tokens = events.TakeWhile(item => item.Name == "token");
        Assert.EndsWith("union [2].", string.Concat(tokens.Select(item => item.Data.GetProperty("text").GetString())));
        var citation = Assert.Single(events, item => item.Name == "citation").Data;
        Assert.Equal(2, citation.GetProperty("index").GetInt32());
        Assert.Equal(quoted, citation.GetProperty("preview").GetString());
    }

    [Fact]
    public async Task Asks_the_model_with_the_five_closest_passages_and_an_output_cap()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        await ChatScenario.StoreDocumentAsync(
            _application,
            new StoredDocument(
                "act.pdf",
                sessionId,
                "Bananas are yellow.",
                "When does the law apply?",
                "the law apply one",
                "the law apply two",
                "the law apply three",
                "the law apply four"));

        using var response = await ChatScenario.AskAsync(visitor, Question);
        await ChatScenario.ReadEventsAsync(response);

        var prompt = Assert.Single(_application.ChatClient.Requests).Single(message => message.Role == ChatRole.User);
        Assert.StartsWith("Sources:\n\n[1] act.pdf\nWhen does the law apply?\n(end of source [1])\n\n", prompt.Text);
        Assert.Contains("[5] act.pdf\n", prompt.Text);
        Assert.DoesNotContain("[6]", prompt.Text);
        Assert.DoesNotContain("Bananas", prompt.Text);
        Assert.Equal(700, Assert.Single(_application.ChatClient.Options)?.MaxOutputTokens);
    }

    [Fact]
    public async Task Searches_only_samples_and_the_visitors_own_ready_documents_of_the_current_model()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        StoredDocument[] documents =
        [
            new("sample.pdf", null, "law apply sample"),
            new("own.pdf", sessionId, "law apply own"),
            new("stranger.pdf", Guid.NewGuid(), Question),
            new("old-model.pdf", sessionId, Question) { EmbeddingModel = "another-model" },
            new("failed.pdf", sessionId, Question) { Status = DocumentStatus.Failed },
            new("processing.pdf", sessionId, Question) { Status = DocumentStatus.Processing },
        ];
        foreach (var document in documents) await ChatScenario.StoreDocumentAsync(_application, document);
        _application.ChatClient.Answer = "Yes [1][2][3][4][5].";

        using var response = await ChatScenario.AskAsync(visitor, Question);
        var events = await ChatScenario.ReadEventsAsync(response);

        var cited = events
            .Where(item => item.Name == "citation")
            .Select(item => item.Data.GetProperty("documentName").GetString())
            .Order();
        Assert.Equal(["own.pdf", "sample.pdf"], cited);
    }

    // A content filter, for example, can end a stream before any word.
    [Theory]
    [InlineData("")]
    [InlineData("  \n ")]
    public async Task Fails_an_answer_without_any_text_and_stores_nothing(string answer)
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("act.pdf", sessionId, Question));
        _application.ChatClient.Answer = answer;

        using var response = await ChatScenario.AskAsync(visitor, Question);
        var events = await ChatScenario.ReadEventsAsync(response);

        Assert.Equal("error", events[^1].Name);
        Assert.Equal("generation_failed", events[^1].Data.GetProperty("code").GetString());
        Assert.DoesNotContain(events, item => item.Name is "citation" or "done");
        Assert.Equal(0, await _application.QueryDatabaseAsync(database => database.Conversations.CountAsync()));
    }

    [Fact]
    public async Task Ends_with_an_error_event_when_the_model_fails_midway()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("act.pdf", sessionId, Question));
        _application.ChatClient.Answer = "It applies [1]";
        _application.ChatClient.Failure = new InvalidOperationException("The model broke.");

        using var response = await ChatScenario.AskAsync(visitor, Question);
        var events = await ChatScenario.ReadEventsAsync(response);

        Assert.Equal(["token", "token", "token", "error"], events.Select(item => item.Name));
        Assert.Equal("generation_failed", events[^1].Data.GetProperty("code").GetString());
    }
}

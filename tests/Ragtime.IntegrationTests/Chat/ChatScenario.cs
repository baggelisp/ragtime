using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.SqlTypes;
using Microsoft.Extensions.DependencyInjection;
using Ragtime.Api.Ai;
using Ragtime.Api.Data.Entities;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Chat;

/// <summary>Visitors, stored documents and the event stream, for the chat tests.</summary>
internal static class ChatScenario
{
    private const string SessionCookie = "ragtime_session=";
    private const string EventPrefix = "event: ";
    private const string DataPrefix = "data: ";

    public static Task<(HttpClient Client, Guid SessionId)> CreateVisitorAsync(RagtimeApplication application) =>
        CreateVisitorAsync(application.CreateClient);

    public static async Task<(HttpClient Client, Guid SessionId)> CreateVisitorAsync(Func<HttpClient> createClient)
    {
        var client = createClient();
        using var response = await client.GetAsync("/api/model", TestContext.Current.CancellationToken);
        var cookie = response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith(SessionCookie));

        return (client, Guid.Parse(cookie[SessionCookie.Length..cookie.IndexOf(';')]));
    }

    public static Task<Guid> StoreDocumentAsync(RagtimeApplication application, StoredDocument stored) =>
        application.QueryDatabaseAsync(async database =>
        {
            var currentModel = application.Services.GetRequiredService<AiSettings>().EmbeddingModel;
            var document = new Document
            {
                Name = stored.Name,
                SessionId = stored.SessionId,
                Status = stored.Status,
                EmbeddingModel = stored.EmbeddingModel ?? currentModel,
                CreatedAt = DateTimeOffset.UtcNow,
                CollectionId = stored.CollectionId
                    ?? await TestCollections.EnsureAsync(database, stored.SessionId),
            };
            document.Chunks.AddRange(stored.Texts.Select((text, index) => new Chunk
            {
                Index = index,
                Text = text,
                Embedding = new SqlVector<float>(FakeEmbeddingGenerator.Embed(text)),
            }));
            database.Documents.Add(document);
            await database.SaveChangesAsync(TestContext.Current.CancellationToken);

            return document.Id;
        });

    public static Task<HttpResponseMessage> AskAsync(
        HttpClient client,
        string? question,
        Guid? conversationId = null,
        Guid[]? collectionIds = null) =>
        client.PostAsJsonAsync(
            "/api/chat",
            new { question, conversationId, collectionIds },
            TestContext.Current.CancellationToken);

    public static async Task<IReadOnlyList<(string Name, JsonElement Data)>> ReadEventsAsync(
        HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        return [.. body.Split("\n\n", StringSplitOptions.RemoveEmptyEntries).Select(Parse)];
    }

    public static async Task<string?> ReadProblemCodeAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        return problem.GetProperty("code").GetString();
    }

    private static (string Name, JsonElement Data) Parse(string block)
    {
        var lines = block.Split('\n');
        var name = lines.Single(line => line.StartsWith(EventPrefix))[EventPrefix.Length..];
        var data = lines.Single(line => line.StartsWith(DataPrefix))[DataPrefix.Length..];

        return (name, JsonSerializer.Deserialize<JsonElement>(data));
    }
}

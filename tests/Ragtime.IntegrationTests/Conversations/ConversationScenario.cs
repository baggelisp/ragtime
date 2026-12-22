using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Data.Entities;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Conversations;

/// <summary>Asking, reading and storing conversations.</summary>
internal static class ConversationScenario
{
    /// <summary>Asks and returns the id that <c>done</c> carries, which is null when nothing was stored.</summary>
    public static async Task<Guid?> ExchangeAsync(HttpClient client, string question, Guid? conversationId = null)
    {
        using var response = await ChatScenario.AskAsync(client, question, conversationId);

        return await ReadConversationIdAsync(response);
    }

    public static async Task<Guid?> ReadConversationIdAsync(HttpResponseMessage response)
    {
        var events = await ChatScenario.ReadEventsAsync(response);
        Assert.Equal("done", events[^1].Name);
        var id = events[^1].Data.GetProperty("conversationId");

        return id.ValueKind == JsonValueKind.Null ? null : id.GetGuid();
    }

    public static Task<JsonElement> GetAsync(HttpClient client, string path) =>
        client.GetFromJsonAsync<JsonElement>(path, TestContext.Current.CancellationToken);

    public static Task<Guid> StoreAsync(RagtimeApplication application, StoredConversation stored) =>
        application.QueryDatabaseAsync(async database =>
        {
            var updatedAt = stored.UpdatedAt ?? application.Time.GetUtcNow();
            var conversation = new Conversation
            {
                SessionId = stored.SessionId,
                Title = stored.Title,
                CreatedAt = stored.CreatedAt ?? updatedAt,
                UpdatedAt = updatedAt,
            };
            conversation.Messages.AddRange(Enumerable.Range(0, stored.Exchanges).Select(index => new Message
            {
                Index = index,
                Question = $"Question {index}",
                Answer = $"Answer {index} [1].",
                Citations = "[]",
                CreatedAt = updatedAt,
            }));
            database.Conversations.Add(conversation);
            await database.SaveChangesAsync(TestContext.Current.CancellationToken);

            return conversation.Id;
        });

    public static Task<List<int>> ReadIndexesAsync(RagtimeApplication application, Guid conversationId) =>
        application.QueryDatabaseAsync(database => database.Messages
            .Where(message => message.ConversationId == conversationId)
            .OrderBy(message => message.Index)
            .Select(message => message.Index)
            .ToListAsync(TestContext.Current.CancellationToken));
}

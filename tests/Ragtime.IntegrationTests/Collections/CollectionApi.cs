using System.Net;
using System.Net.Http.Json;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Collections;

/// <summary>The collection endpoints as the front end uses them.</summary>
internal static class CollectionApi
{
    private const string Path = "/api/collections";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> CreateCollectionAsync(this HttpClient visitor, string? name) =>
        visitor.PostAsJsonAsync(Path, new { name }, Cancellation);

    public static async Task<CollectionJson> AddCollectionAsync(this HttpClient visitor, string name)
    {
        using var response = await visitor.CreateCollectionAsync(name);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<CollectionJson>(Cancellation))!;
    }

    public static async Task<CollectionJson[]> ListCollectionsAsync(this HttpClient visitor) =>
        (await visitor.GetFromJsonAsync<CollectionJson[]>(Path, Cancellation))!;

    public static Task<HttpResponseMessage> DeleteCollectionAsync(this HttpClient visitor, Guid id) =>
        visitor.DeleteAsync($"{Path}/{id}", Cancellation);
}

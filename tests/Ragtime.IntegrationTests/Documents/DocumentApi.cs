using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

namespace Ragtime.IntegrationTests.Documents;

/// <summary>The document endpoints as the front end uses them.</summary>
internal static class DocumentApi
{
    private const string Path = "/api/documents";
    private static readonly TimeSpan PollDelay = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan PollTimeout = TimeSpan.FromSeconds(20);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> UploadAsync(
        this HttpClient visitor,
        string name,
        byte[] bytes,
        string? collectionId = null)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        var form = new MultipartFormDataContent { { file, "file", name } };
        if (collectionId is not null) form.Add(new StringContent(collectionId), "collectionId");

        return visitor.PostAsync(Path, form, Cancellation);
    }

    public static Task<HttpResponseMessage> UploadAsync(
        this HttpClient visitor,
        string name,
        string text,
        string? collectionId = null) =>
        visitor.UploadAsync(name, Encoding.UTF8.GetBytes(text), collectionId);

    public static async Task<DocumentJson> UploadDocumentAsync(
        this HttpClient visitor,
        string name,
        string text,
        Guid? collectionId = null)
    {
        using var response = await visitor.UploadAsync(name, text, collectionId?.ToString());
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<DocumentJson>(Cancellation))!;
    }

    public static async Task<DocumentJson[]> ListDocumentsAsync(this HttpClient visitor) =>
        (await visitor.GetFromJsonAsync<DocumentJson[]>(Path, Cancellation))!;

    public static Task<HttpResponseMessage> DeleteDocumentAsync(this HttpClient visitor, Guid id) =>
        visitor.DeleteAsync($"{Path}/{id}", Cancellation);

    public static Task<HttpResponseMessage> GetPassageAsync(this HttpClient visitor, Guid documentId, Guid chunkId) =>
        visitor.GetAsync($"{Path}/{documentId}/chunks/{chunkId}", Cancellation);

    public static async Task<DocumentJson> WaitForDocumentAsync(
        this HttpClient visitor,
        string name,
        string status = "ready")
    {
        DocumentJson? document = null;
        await EventuallyAsync(async () =>
        {
            document = (await visitor.ListDocumentsAsync()).SingleOrDefault(candidate => candidate.Name == name);

            return document?.Status == status;
        });

        return document!;
    }

    public static async Task EventuallyAsync(Func<Task<bool>> condition)
    {
        var deadline = DateTime.UtcNow + PollTimeout;
        while (!await condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "The expected state was not reached in time.");
            await Task.Delay(PollDelay, Cancellation);
        }
    }

    public static async Task AssertProblemAsync(this HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var body = await response.Content.ReadAsStringAsync(Cancellation);

        Assert.Equal(status, response.StatusCode);
        Assert.Contains($"\"code\":\"{code}\"", body);
    }
}

using System.Net;
using System.Text;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Documents;

public sealed class UploadTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const int MaxFileBytes = 1000;

    private readonly RagtimeApplication _application = new(
        sqlServer,
        new Dictionary<string, string?> { ["Documents:MaxFileBytes"] = $"{MaxFileBytes}" });

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Accepts_a_file_as_processing()
    {
        using var visitor = _application.CreateClient();

        using var response = await visitor.UploadAsync("../folder/Σημειώσεις.txt", "Some notes.");

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("\"status\":\"processing\"", body);
        Assert.Contains("\"failureCode\":null", body);
        Assert.Contains("\"isSample\":false", body);
        var document = Assert.Single(await visitor.ListDocumentsAsync());
        Assert.Equal("Σημειώσεις.txt", document.Name);
    }

    public static TheoryData<string, byte[], HttpStatusCode, string> RejectedFiles => new()
    {
        { "empty.txt", [], HttpStatusCode.BadRequest, "file_empty" },
        { "tool.exe", [1, 2, 3], HttpStatusCode.BadRequest, "file_type_not_supported" },
        { "fake.pdf", "Just text."u8.ToArray(), HttpStatusCode.BadRequest, "file_type_not_supported" },
        { "fake.docx", "%PDF-1.7"u8.ToArray(), HttpStatusCode.BadRequest, "file_type_not_supported" },
        { "binary.md", [0, 1, 2], HttpStatusCode.BadRequest, "file_type_not_supported" },
        { "long.txt", Encoding.UTF8.GetBytes(new string('a', MaxFileBytes + 1)),
            HttpStatusCode.RequestEntityTooLarge, "file_too_large" },
        { "huge.txt", new byte[1_000_000], HttpStatusCode.RequestEntityTooLarge, "file_too_large" },
    };

    [Theory]
    [MemberData(nameof(RejectedFiles))]
    public async Task Rejects_a_bad_file(string name, byte[] bytes, HttpStatusCode status, string code)
    {
        using var visitor = _application.CreateClient();

        using var response = await visitor.UploadAsync(name, bytes);

        await response.AssertProblemAsync(status, code);
        Assert.Empty(await visitor.ListDocumentsAsync());
    }

    [Fact]
    public async Task Accepts_a_file_of_exactly_the_largest_size()
    {
        using var visitor = _application.CreateClient();

        using var response = await visitor.UploadAsync("full.txt", new string('a', MaxFileBytes));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
    }

    [Fact]
    public async Task Asks_for_a_file_when_there_is_none()
    {
        using var visitor = _application.CreateClient();
        using var otherField = new MultipartFormDataContent { { new StringContent("value"), "note" } };
        using var noForm = new StringContent("{}", Encoding.UTF8, "application/json");

        foreach (var content in new HttpContent[] { otherField, noForm })
        {
            using var response = await visitor.PostAsync(
                "/api/documents",
                content,
                TestContext.Current.CancellationToken);

            await response.AssertProblemAsync(HttpStatusCode.BadRequest, "file_missing");
        }
    }

    [Fact]
    public async Task Keeps_the_file_limit_under_concurrent_uploads()
    {
        using var visitor = _application.CreateClient();
        await visitor.ListDocumentsAsync();

        var responses = await Task.WhenAll(Enumerable.Range(1, 9)
            .Select(number => visitor.UploadAsync($"file{number}.txt", "Some notes.")));

        Assert.Equal(5, responses.Count(response => response.StatusCode == HttpStatusCode.Accepted));
        foreach (var rejected in responses.Where(response => response.StatusCode != HttpStatusCode.Accepted))
        {
            await rejected.AssertProblemAsync(HttpStatusCode.Conflict, "too_many_files");
        }

        Assert.Equal(5, (await visitor.ListDocumentsAsync()).Length);
    }

    [Fact]
    public async Task Limits_uploads_per_hour()
    {
        await using var application = new RagtimeApplication(
            sqlServer,
            new Dictionary<string, string?> { ["RateLimits:UploadsPerHour"] = "1" });
        using var visitor = application.CreateClient();
        await visitor.UploadDocumentAsync("first.txt", "Some notes.");

        using var response = await visitor.UploadAsync("second.txt", "More notes.");

        await response.AssertProblemAsync(HttpStatusCode.TooManyRequests, "rate_limited");
    }
}

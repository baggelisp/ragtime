using System.Collections.Concurrent;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Chat;

public sealed class ChatFailureTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string Question = "Which secret applies?";
    private const int MaxBodyBytes = 16 * 1024;
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Theory]
    [InlineData("{\"question\":")]
    [InlineData("{\"question\":5}")]
    [InlineData("not json")]
    public async Task Treats_broken_json_as_a_missing_question(string body)
    {
        using var visitor = _application.CreateClient();

        using var response = await PostAsync(visitor, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("question_missing", await ChatScenario.ReadProblemCodeAsync(response));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Refuses_a_body_over_16_kilobytes(bool declaresLength)
    {
        using var visitor = _application.CreateClient();
        var body = $"{{\"question\":\"Hi\",\"padding\":\"{new string('a', MaxBodyBytes)}\"}}";
        using HttpContent content = declaresLength
            ? new StringContent(body, Encoding.UTF8, "application/json")
            : new StreamContent(new UnsizedStream(Encoding.UTF8.GetBytes(body)))
            {
                Headers = { { "Content-Type", "application/json" } },
            };

        using var response = await visitor.PostAsync("/api/chat", content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("question_too_long", await ChatScenario.ReadProblemCodeAsync(response));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Answers_502_when_a_model_fails_before_the_answer_starts(bool embeddingFails)
    {
        using var log = new ErrorMessages();
        await using var application = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<ILoggerProvider>(log)));
        using var visitor = application.CreateClient();
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("sample.pdf", null, "A sample."));
        var failure = new HttpRequestException("The model server is gone.");
        if (embeddingFails) _application.EmbeddingGenerator.Failure = failure;
        // With nothing to say, the fake fails before its first word.
        else (_application.ChatClient.Answer, _application.ChatClient.Failure) = (string.Empty, failure);

        using var response = await ChatScenario.AskAsync(visitor, Question);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("model_unavailable", await ChatScenario.ReadProblemCodeAsync(response));
        var message = Assert.Single(log.Messages);
        Assert.Contains("The model server is gone.", message);
        Assert.DoesNotContain("secret", message);
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string body) => client.PostAsync(
        "/api/chat",
        new StringContent(body, Encoding.UTF8, "application/json"),
        TestContext.Current.CancellationToken);

    /// <summary>A body whose length is not known in advance, so no Content-Length is sent.</summary>
    private sealed class UnsizedStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override bool CanSeek => false;
    }

    private sealed class ErrorMessages : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Messages { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel)) Messages.Enqueue($"{formatter(state, exception)} {exception}");
        }

        public void Dispose() { }
    }
}

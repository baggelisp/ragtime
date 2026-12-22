using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Chat;

public sealed class ChatDisconnectTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Cancels_the_model_without_logging_an_error_when_the_visitor_leaves()
    {
        using var model = new EndlessChatClient();
        using var errors = new ErrorLog();
        await using var endless = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IChatClient>(model);
            services.AddSingleton<ILoggerProvider>(errors);
        }));
        // The host has to be running first: it would otherwise remove the sample while it starts.
        using var visitor = endless.CreateClient();
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("sample.pdf", null, "A sample."));
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
        {
            Content = JsonContent.Create(new { question = "A sample?" }),
        };

        using (var response = await visitor.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            TestContext.Current.CancellationToken))
        {
            await using var body = await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken);
            using var reader = new StreamReader(body);
            Assert.Equal("event: token", await reader.ReadLineAsync(TestContext.Current.CancellationToken));
        }

        var wasCancelled = await model.Finished.WaitAsync(Patience, TestContext.Current.CancellationToken);
        await Task.Delay(TimeSpan.FromMilliseconds(200), TestContext.Current.CancellationToken);
        Assert.True(wasCancelled);
        Assert.Empty(errors.Messages);
    }

    private sealed class EndlessChatClient : IChatClient
    {
        private readonly TaskCompletionSource<bool> _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Completes when the stream ends, with whether it was cancelled.</summary>
        public Task<bool> Finished => _finished.Task;

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            try
            {
                yield return new ChatResponseUpdate(ChatRole.Assistant, "Thinking");
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            finally
            {
                _finished.TrySetResult(cancellationToken.IsCancellationRequested);
            }
        }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }

    private sealed class ErrorLog : ILoggerProvider, ILogger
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

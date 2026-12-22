using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Ragtime.IntegrationTests.Infrastructure;

/// <summary>Collects what the app itself logs as an error.</summary>
public sealed class ErrorLog : ILoggerProvider
{
    private const string AppCategories = "Ragtime.Api";

    public ConcurrentQueue<string> Messages { get; } = new();

    public ILogger CreateLogger(string categoryName) =>
        new CategoryLogger(this, categoryName.StartsWith(AppCategories, StringComparison.Ordinal));

    public void Dispose() { }

    private sealed class CategoryLogger(ErrorLog log, bool isRecorded) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => isRecorded && logLevel >= LogLevel.Error;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel)) log.Messages.Enqueue($"{formatter(state, exception)} {exception}");
        }
    }
}

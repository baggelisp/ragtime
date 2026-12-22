using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Ragtime.IntegrationTests.Infrastructure;

/// <summary>Collects what the app itself logs, from errors up unless told otherwise.</summary>
public sealed class ErrorLog(LogLevel minimum = LogLevel.Error) : ILoggerProvider
{
    private const string AppCategories = "Ragtime.Api";

    private LogLevel Minimum { get; } = minimum;

    public ConcurrentQueue<string> Messages { get; } = new();

    public ILogger CreateLogger(string categoryName) =>
        new CategoryLogger(this, categoryName.StartsWith(AppCategories, StringComparison.Ordinal));

    public void Dispose() { }

    private sealed class CategoryLogger(ErrorLog log, bool isRecorded) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => isRecorded && logLevel >= log.Minimum;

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

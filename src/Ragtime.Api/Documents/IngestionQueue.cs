using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Ragtime.Api.Documents;

/// <summary>
/// Documents waiting to be ingested. A document is held once, from being queued until it is completed, so queueing
/// it again meanwhile does nothing. The database holds the truth, so nothing is lost on a restart.
/// </summary>
internal sealed class IngestionQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();
    private readonly ConcurrentDictionary<Guid, bool> _held = new();

    public int Count => _channel.Reader.Count;

    public void Enqueue(Guid documentId)
    {
        if (_held.TryAdd(documentId, true)) _channel.Writer.TryWrite(documentId);
    }

    public void Complete(Guid documentId) => _held.TryRemove(documentId, out _);

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

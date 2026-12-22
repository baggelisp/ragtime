using System.Threading.Channels;

namespace Ragtime.Api.Documents;

/// <summary>Documents waiting to be ingested. The database holds the truth, so nothing is lost on a restart.</summary>
internal sealed class IngestionQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();

    public void Enqueue(Guid documentId) => _channel.Writer.TryWrite(documentId);

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

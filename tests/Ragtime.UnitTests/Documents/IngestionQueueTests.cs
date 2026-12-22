using Ragtime.Api.Documents;

namespace Ragtime.UnitTests.Documents;

public sealed class IngestionQueueTests
{
    [Fact]
    public async Task Holds_a_document_once_until_it_is_completed()
    {
        var queue = new IngestionQueue();
        var id = Guid.NewGuid();
        queue.Enqueue(id);
        queue.Enqueue(id);
        Assert.Equal(1, queue.Count);

        await using var reader = queue.ReadAllAsync(TestContext.Current.CancellationToken).GetAsyncEnumerator(
            TestContext.Current.CancellationToken);
        await reader.MoveNextAsync();
        // Still being worked on.
        queue.Enqueue(id);
        Assert.Equal(0, queue.Count);

        queue.Complete(id);
        queue.Enqueue(id);
        Assert.Equal(1, queue.Count);
    }
}

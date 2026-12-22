using Microsoft.Extensions.AI;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Documents;

/// <summary>The fake embeddings, plus a record of each batch and a gate that holds them back.</summary>
internal sealed class RecordingEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
{
    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource Gate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public List<int> BatchSizes { get; } = [];

    public async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var batch = values.ToList();
        BatchSizes.Add(batch.Count);
        Started.TrySetResult();
        await Gate.Task.WaitAsync(cancellationToken);

        return new GeneratedEmbeddings<Embedding<float>>(
            batch.Select(value => new Embedding<float>(FakeEmbeddingGenerator.Embed(value))));
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}

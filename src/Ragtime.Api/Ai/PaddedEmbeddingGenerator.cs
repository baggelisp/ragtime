using Microsoft.Extensions.AI;

namespace Ragtime.Api.Ai;

/// <summary>
/// Brings the vectors of any model to one column size. Trailing zeros change neither the dot product nor the
/// length of a vector, so cosine distances stay exactly the same.
/// </summary>
internal sealed class PaddedEmbeddingGenerator(
    IEmbeddingGenerator<string, Embedding<float>> innerGenerator,
    int dimensions) : DelegatingEmbeddingGenerator<string, Embedding<float>>(innerGenerator)
{
    public override async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var embeddings = await base.GenerateAsync(values, options, cancellationToken);

        foreach (var embedding in embeddings) embedding.Vector = Pad(embedding.Vector);

        return embeddings;
    }

    private ReadOnlyMemory<float> Pad(ReadOnlyMemory<float> vector)
    {
        if (vector.Length == dimensions) return vector;

        if (vector.Length > dimensions)
        {
            throw new InvalidOperationException(
                $"The embedding model returns {vector.Length} dimensions, but the database stores {dimensions}. "
                + "Choose a model with fewer dimensions.");
        }

        var padded = new float[dimensions];
        vector.CopyTo(padded);

        return padded;
    }
}

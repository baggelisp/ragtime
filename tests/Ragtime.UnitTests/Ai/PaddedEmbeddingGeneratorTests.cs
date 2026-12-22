using System.Numerics.Tensors;
using Microsoft.Extensions.AI;
using Ragtime.Api.Ai;

namespace Ragtime.UnitTests.Ai;

public sealed class PaddedEmbeddingGeneratorTests
{
    private const int Dimensions = 8;
    private const float Tolerance = 0.0001f;

    [Fact]
    public async Task Pads_short_vectors_without_changing_their_similarity()
    {
        float[] first = [0.2f, 0.9f, 0.1f];
        float[] second = [0.7f, 0.1f, 0.4f];
        using var generator = new PaddedEmbeddingGenerator(new FixedGenerator(first, second), Dimensions);

        var embeddings = await generator.GenerateAsync(
            ["first", "second"],
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.All(embeddings, embedding => Assert.Equal(Dimensions, embedding.Vector.Length));
        Assert.Equal(
            TensorPrimitives.CosineSimilarity(first, second),
            TensorPrimitives.CosineSimilarity(embeddings[0].Vector.Span, embeddings[1].Vector.Span),
            Tolerance);
    }

    [Fact]
    public async Task Rejects_vectors_the_column_cannot_hold()
    {
        using var generator = new PaddedEmbeddingGenerator(new FixedGenerator(new float[Dimensions + 1]), Dimensions);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => generator.GenerateAsync(["text"], cancellationToken: TestContext.Current.CancellationToken));

        Assert.Contains("fewer dimensions", exception.Message);
    }

    private sealed class FixedGenerator(params float[][] vectors) : IEmbeddingGenerator<string, Embedding<float>>
    {
        public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
            IEnumerable<string> values,
            EmbeddingGenerationOptions? options = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(
                vectors.Select(vector => new Embedding<float>(vector))));

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }
}

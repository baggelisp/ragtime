using System.IO.Hashing;
using System.Text;
using Microsoft.Extensions.AI;
using Ragtime.Api.Data.Entities;

namespace Ragtime.IntegrationTests.Infrastructure;

/// <summary>A bag-of-words embedding: texts that share words are close, so vector search behaves predictably.</summary>
public sealed class FakeEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
{
    private static readonly char[] Separators = [' ', '\n', '\r', '\t', '.', ',', '?', '!', ':', ';', '(', ')'];

    public Exception? Failure { get; set; }

    /// <summary>Awaited before answering, to stand for a slow model.</summary>
    public Func<CancellationToken, Task>? Hold { get; set; }

    public int Calls { get; private set; }

    public async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Calls++;
        if (Hold is not null) await Hold(cancellationToken);
        if (Failure is not null) throw Failure;

        return new GeneratedEmbeddings<Embedding<float>>(
            values.Select(value => new Embedding<float>(Embed(value))));
    }

    public static float[] Embed(string text)
    {
        var vector = new float[Chunk.EmbeddingDimensions];
        foreach (var word in text.ToLowerInvariant().Split(Separators, StringSplitOptions.RemoveEmptyEntries))
        {
            vector[XxHash32.HashToUInt32(Encoding.UTF8.GetBytes(word)) % Chunk.EmbeddingDimensions] += 1;
        }

        // A zero vector has no direction, so its cosine distance would be undefined.
        if (vector.All(value => value == 0)) vector[0] = 1;

        return vector;
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}

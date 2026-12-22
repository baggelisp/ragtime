using Ragtime.Api.Documents;

namespace Ragtime.UnitTests.Documents;

public sealed class TextChunkerTests
{
    private const int MaxTokens = 60;
    private const int OverlapTokens = 15;

    private readonly TextChunker _chunker = new(MaxTokens, OverlapTokens);

    [Fact]
    public void Keeps_short_text_as_one_chunk()
    {
        var chunk = Assert.Single(_chunker.Split("  A short note.\n\nWith two paragraphs.  "));

        Assert.Equal("A short note.\n\nWith two paragraphs.", chunk);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \n\n\t ")]
    public void Returns_no_chunks_for_blank_text(string text) => Assert.Empty(_chunker.Split(text));

    [Fact]
    public void Splits_long_text_with_overlap()
    {
        var text = string.Join(" ", Enumerable.Range(1, 60).Select(number => $"Sentence number {number} ends here."));

        var chunks = _chunker.Split(text);

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, chunk => Assert.InRange(TextChunker.CountTokens(chunk), 1, MaxTokens));
        Assert.All(chunks, chunk => Assert.EndsWith("ends here.", chunk));
        Assert.All(chunks, chunk => Assert.StartsWith("Sentence number", chunk));
        foreach (var (previous, next) in chunks.Zip(chunks.Skip(1)))
        {
            var shared = next[..(next.IndexOf('.') + 1)];
            Assert.Contains(shared, previous);
        }

        AssertCoversAll(text, chunks);
    }

    [Fact]
    public void Splits_without_overlap_when_none_is_wanted()
    {
        var text = string.Join(" ", Enumerable.Range(1, 60).Select(number => $"Sentence number {number} ends here."));

        var chunks = new TextChunker(MaxTokens, 0).Split(text);

        Assert.Equal(text, string.Join(" ", chunks));
    }

    [Fact]
    public void Prefers_to_end_at_a_paragraph()
    {
        var first = string.Join(" ", Enumerable.Repeat("The first paragraph talks about apples.", 5));
        var second = string.Join(" ", Enumerable.Repeat("The second paragraph talks about pears.", 5));

        var chunks = _chunker.Split($"{first}\n\n{second}");

        Assert.Equal(first, chunks[0]);
    }

    public static TheoryData<string> AwkwardTexts => new()
    {
        new string('a', 3000),
        string.Join("", Enumerable.Repeat("数据保护法律适用于所有系统", 60)),
        string.Join("", Enumerable.Repeat("👩‍👩‍👧‍👦", 80)),
        string.Join(" ", Enumerable.Range(1, 700).Select(number => $"word{number}")),
        "Short.\n\n" + new string('x', 2000) + "\n\nShort again.",
        "Start." + new string(' ', 5000) + "End.",
        string.Join("\n\n", Enumerable.Range(1, 80).Select(number => $"Άρθρο {number}; ισχύει από το 2026.")),
    };

    [Theory]
    [MemberData(nameof(AwkwardTexts))]
    public void Loses_no_text_and_respects_the_limit_on_awkward_input(string text)
    {
        var chunks = _chunker.Split(text);

        Assert.All(chunks, chunk => Assert.False(string.IsNullOrWhiteSpace(chunk)));
        Assert.All(chunks, chunk => Assert.InRange(TextChunker.CountTokens(chunk), 1, MaxTokens));
        Assert.All(chunks, chunk => Assert.False(char.IsLowSurrogate(chunk[0])));
        Assert.All(chunks, chunk => Assert.False(char.IsHighSurrogate(chunk[^1])));
        AssertCoversAll(text, chunks);
    }

    [Fact]
    public void Terminates_when_the_overlap_is_nearly_the_whole_chunk()
    {
        var text = string.Join(" ", Enumerable.Range(1, 200).Select(number => $"w{number}."));

        var chunks = new TextChunker(10, 9).Split(text);

        AssertCoversAll(text, chunks);
    }

    /// <summary>Every chunk is a piece of the text, and only whitespace lies between one chunk and the next.</summary>
    private static void AssertCoversAll(string text, IReadOnlyList<string> chunks)
    {
        var covered = 0;
        var previousStart = -1;
        foreach (var chunk in chunks)
        {
            var nextText = covered;
            while (nextText < text.Length && char.IsWhiteSpace(text[nextText])) nextText++;

            // The latest place that leaves no gap, because repetitive text matches in many places.
            var start = Math.Min(nextText, text.Length - chunk.Length);
            while (start > previousStart && !text.AsSpan(start).StartsWith(chunk, StringComparison.Ordinal)) start--;

            Assert.True(start > previousStart, "A chunk left a gap, went back or is not part of the text.");
            previousStart = start;
            covered = Math.Max(covered, start + chunk.Length);
        }

        Assert.True(string.IsNullOrWhiteSpace(text[covered..]), $"Text after {covered} is missing.");
    }
}

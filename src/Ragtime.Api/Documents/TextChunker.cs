using Microsoft.ML.Tokenizers;

namespace Ragtime.Api.Documents;

/// <summary>
/// Cuts text into overlapping pieces of at most <c>maxTokens</c>, preferably between paragraphs, then between
/// sentences, then between words. Every chunk is a slice of the text, and only whitespace is left out.
/// </summary>
internal sealed class TextChunker(int maxTokens, int overlapTokens)
{
    // Bounds how much text the tokenizer looks at for one chunk. Tokens are rarely longer than this.
    private const int MaxCharactersPerToken = 16;
    private const string SentenceEnds = ".!?;…。！？";

    private static readonly TiktokenTokenizer Tokenizer = TiktokenTokenizer.CreateForEncoding("o200k_base");

    public static int CountTokens(string text) => Tokenizer.CountTokens(text);

    public IReadOnlyList<string> Split(string text)
    {
        var source = new ChunkSource(text, FindBreaks(text));
        var chunks = new List<string>();
        var start = 0;
        var previousEnd = 0;

        while (previousEnd < text.Length)
        {
            var end = DecideEnd(source, new Progress(start, previousEnd));
            if (end <= previousEnd)
            {
                // The overlap left no room for anything new, so go on without it.
                start = previousEnd;
                continue;
            }

            var chunk = text[start..end].Trim();
            if (chunk.Length > 0) chunks.Add(chunk);

            previousEnd = end;
            start = DecideNextStart(source, start..end);
        }

        return chunks;
    }

    /// <summary>Where the next chunk ends.</summary>
    private int DecideEnd(ChunkSource source, Progress progress)
    {
        var (text, breaks) = source;
        var start = progress.Start;
        var budget = maxTokens;
        while (true)
        {
            var window = (int)Math.Min(text.Length - start, (long)budget * MaxCharactersPerToken);
            var fitting = Tokenizer.GetIndexByTokenCount(text.AsSpan(start, window), budget, out _, out _);
            var limit = AvoidSplitCharacter(text, start..(start + fitting));
            var end = limit == text.Length ? limit : DecideCut(breaks, progress, limit);

            // Cutting can change how the last characters are tokenized, so check the finished chunk.
            var excess = Tokenizer.CountTokens(text.AsSpan(start, end - start).Trim()) - maxTokens;
            if (excess <= 0 || budget <= excess) return end;

            budget -= excess;
        }
    }

    private static int DecideCut(TextBreaks breaks, Progress progress, int limit)
    {
        var halfway = progress.Start + ((limit - progress.Start) / 2);
        var earliest = Math.Max(halfway, progress.PreviousEnd + 1);

        return FindLastOrNull(breaks.Paragraphs, earliest, limit)
            ?? FindLastOrNull(breaks.Sentences, earliest, limit)
            ?? FindLastOrNull(breaks.Words, progress.PreviousEnd + 1, limit)
            ?? limit;
    }

    /// <summary>Where the following chunk begins, so that it repeats the last sentences or words of this one.</summary>
    private int DecideNextStart(ChunkSource source, Range chunk)
    {
        var (text, breaks) = source;
        var (start, end) = (chunk.Start.Value, chunk.End.Value);
        if (end == text.Length || overlapTokens == 0) return end;

        var tail = Tokenizer.GetIndexByTokenCountFromEnd(
            text.AsSpan(start, end - start),
            overlapTokens,
            out _,
            out _);
        var earliest = Math.Max(start + 1, start + tail);

        return FindFirstOrNull(breaks.Sentences, earliest, end - 1)
            ?? FindFirstOrNull(breaks.Words, earliest, end - 1)
            ?? end;
    }

    private static int AvoidSplitCharacter(string text, Range chunk)
    {
        var (start, end) = (chunk.Start.Value, chunk.End.Value);
        if (end < text.Length && end > start && char.IsLowSurrogate(text[end])) end--;

        // A single character longer than the budget still has to move the chunk forward.
        if (end > start) return end;

        return Math.Min(text.Length, start + (char.IsHighSurrogate(text[start]) ? 2 : 1));
    }

    /// <summary>Every position where a word, a sentence or a paragraph begins.</summary>
    private static TextBreaks FindBreaks(string text)
    {
        var breaks = new TextBreaks([], [], []);
        var lineBreaks = 0;
        var lastVisible = '\0';

        for (var position = 0; position < text.Length; position++)
        {
            var character = text[position];
            if (char.IsWhiteSpace(character))
            {
                if (character == '\n') lineBreaks++;
                continue;
            }

            if (position > 0 && char.IsWhiteSpace(text[position - 1]))
            {
                breaks.Words.Add(position);
                if (lineBreaks > 1 || SentenceEnds.Contains(lastVisible)) breaks.Sentences.Add(position);
                if (lineBreaks > 1) breaks.Paragraphs.Add(position);
            }

            lineBreaks = 0;
            lastVisible = character;
        }

        return breaks;
    }

    private static int? FindLastOrNull(List<int> positions, int minimum, int maximum)
    {
        var found = positions.BinarySearch(maximum);
        var index = found >= 0 ? found : ~found - 1;

        return index >= 0 && positions[index] >= minimum ? positions[index] : null;
    }

    private static int? FindFirstOrNull(List<int> positions, int minimum, int maximum)
    {
        var found = positions.BinarySearch(minimum);
        var index = found >= 0 ? found : ~found;

        return index < positions.Count && positions[index] <= maximum ? positions[index] : null;
    }

    private sealed record ChunkSource(string Text, TextBreaks Breaks);

    private sealed record TextBreaks(List<int> Words, List<int> Sentences, List<int> Paragraphs);

    /// <summary>Where the current chunk starts, and how far the text is covered already.</summary>
    private readonly record struct Progress(int Start, int PreviousEnd);
}

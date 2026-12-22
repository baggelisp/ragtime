using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Ragtime.Api.Chat;

/// <summary>
/// Small models often quote one passage and write the number of another. A claim comes before its number, so while
/// the answer streams, a number is replaced when the claim's own words clearly come from a different passage. Claims
/// in the model's own words are left alone, since their words prove nothing.
/// </summary>
/// <param name="passages">In the order of their numbers. It may grow while the answer is written.</param>
public sealed partial class CitationCorrector(IReadOnlyList<Passage> passages)
{
    private const int WordsPerPhrase = 3;
    private const int MinPhrases = 4;

    // Shares of the claim's phrases that a passage contains.
    private const double MinShareToCorrect = 0.5;
    private const double MaxShareOfWrongPassage = 0.25;

    private readonly List<HashSet<string>> _passagePhrases = [];
    private readonly StringBuilder _claim = new();
    private readonly StringBuilder _marker = new();

    /// <summary>The next words to send. The beginning of a marker is held back until it is complete.</summary>
    public string Push(string text)
    {
        var ready = new StringBuilder();
        foreach (var character in text)
        {
            if (_marker.Length > 0 && !IsPartOfMarker(character)) Release(ready);

            if (_marker.Length > 0 || character == '[')
            {
                _marker.Append(character);
                if (character == ']') Complete(ready);
                continue;
            }

            ready.Append(character);
            if (character == '\n') _claim.Clear();
            else _claim.Append(character);
        }

        return ready.ToString();
    }

    /// <summary>What is still held back when the answer ends.</summary>
    public string Finish()
    {
        var rest = _marker.ToString();
        _marker.Clear();

        return rest;
    }

    private static bool IsPartOfMarker(char character) =>
        char.IsAsciiDigit(character) || character is ' ' or ',' or ']';

    /// <summary>It was no marker after all, just a bracket.</summary>
    private void Release(StringBuilder ready)
    {
        ready.Append(_marker);
        _claim.Append(_marker);
        _marker.Clear();
    }

    private void Complete(StringBuilder ready)
    {
        var numbers = CitationParser.Parse(_marker.ToString(), int.MaxValue);
        if (numbers.Count == 0)
        {
            Release(ready);
            return;
        }

        var corrected = DecideCorrectionOrNull(numbers);
        ready.Append(corrected is null ? _marker : $"[{corrected.Value.ToString(CultureInfo.InvariantCulture)}]");
        _marker.Clear();
        _claim.Clear();
    }

    private int? DecideCorrectionOrNull(IReadOnlyList<int> numbers)
    {
        var claim = SplitIntoPhrases(_claim.ToString());
        if (claim.Count < MinPhrases) return null;

        for (var index = _passagePhrases.Count; index < passages.Count; index++)
        {
            _passagePhrases.Add(SplitIntoPhrases(passages[index].Text));
        }

        var shares = _passagePhrases.ConvertAll(phrases => (double)claim.Count(phrases.Contains) / claim.Count);
        if (shares.Count == 0 || shares.Max() < MinShareToCorrect) return null;

        var isSupported = numbers.Any(number => number <= shares.Count && shares[number - 1] > MaxShareOfWrongPassage);

        return isSupported ? null : shares.IndexOf(shares.Max()) + 1;
    }

    private static HashSet<string> SplitIntoPhrases(string text)
    {
        var words = Word().Matches(text).Select(word => word.Value.ToUpperInvariant()).ToArray();

        return
        [
            .. Enumerable.Range(0, Math.Max(0, words.Length - WordsPerPhrase + 1))
                .Select(start => string.Join(' ', words, start, WordsPerPhrase)),
        ];
    }

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Word();
}

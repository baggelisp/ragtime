using System.Globalization;
using System.Text.RegularExpressions;

namespace Ragtime.Api.Chat;

/// <summary>Finds which passages an answer referenced, as <c>[1]</c>, <c>[1, 2]</c> or <c>[1][2]</c>.</summary>
public static partial class CitationParser
{
    private const string NumbersGroup = "numbers";

    /// <summary>The distinct numbers from 1 to <paramref name="passageCount"/>, in order of first use.</summary>
    public static IReadOnlyList<int> Parse(string answer, int passageCount) =>
        [.. Marker().Matches(answer)
            .SelectMany(marker => marker.Groups[NumbersGroup].Value.Split(','))
            .Select(DecideNumberOrNull)
            .OfType<int>()
            .Where(number => number >= 1 && number <= passageCount)
            .Distinct()];

    private static int? DecideNumberOrNull(string text) =>
        int.TryParse(text, NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite,
            CultureInfo.InvariantCulture, out var number)
            ? number
            : null;

    [GeneratedRegex(@"\[(?<numbers>\s*[0-9]+(?:\s*,\s*[0-9]+)*\s*)\]")]
    private static partial Regex Marker();
}

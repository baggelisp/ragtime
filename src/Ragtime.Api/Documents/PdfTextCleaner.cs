using System.Text;
using System.Text.RegularExpressions;

namespace Ragtime.Api.Documents;

/// <summary>
/// Turns page layout back into text: running headers and footers go, and lines that only the page width broke are
/// joined, so passages read well and chunks spend their tokens on content.
/// </summary>
internal static partial class PdfTextCleaner
{
    private const int EdgeLines = 2;
    private const int MinimumRepeats = 3;
    private const double MinimumShareOfPages = 0.5;
    private const char LineBreak = '\n';
    private const char Hyphen = '-';

    public static IReadOnlyList<string> Clean(IReadOnlyList<string> pages)
    {
        var pageLines = pages.Select(SplitLines).ToList();
        var runningLines = FindRunningLines(pageLines);

        return [.. pageLines.Select(lines => JoinBrokenLines(RemoveRunningLines(lines, runningLines)))];
    }

    private static List<string> SplitLines(string page) =>
        [.. page.ReplaceLineEndings("\n").Trim().Split(LineBreak).Select(line => line.Trim())];

    private static HashSet<string> FindRunningLines(List<List<string>> pages)
    {
        var minimumPages = Math.Max(MinimumRepeats, pages.Count * MinimumShareOfPages);

        return pages
            .SelectMany(lines => FindEdgeIndexes(lines).Select(index => CreateSignature(lines[index])).Distinct())
            .GroupBy(signature => signature)
            .Where(group => group.Count() >= minimumPages)
            .Select(group => group.Key)
            .ToHashSet();
    }

    private static List<string> RemoveRunningLines(List<string> lines, HashSet<string> runningLines)
    {
        var removedIndexes = FindEdgeIndexes(lines)
            .Where(index => runningLines.Contains(CreateSignature(lines[index])))
            .ToHashSet();

        return [.. lines.Where((_, index) => !removedIndexes.Contains(index))];
    }

    private static IEnumerable<int> FindEdgeIndexes(List<string> lines)
    {
        var filledIndexes = Enumerable.Range(0, lines.Count).Where(index => lines[index].Length > 0).ToList();

        return filledIndexes.Take(EdgeLines).Union(filledIndexes.TakeLast(EdgeLines));
    }

    /// <summary>Equal for the same header on left and right pages, whatever the page number and word order.</summary>
    private static string CreateSignature(string line) =>
        string.Join(' ', Digits().Replace(line, "#").Split(' ', StringSplitOptions.RemoveEmptyEntries).Order());

    private static string JoinBrokenLines(List<string> lines)
    {
        var text = new StringBuilder();
        var previousLine = string.Empty;

        foreach (var line in lines)
        {
            if (text.Length > 0) text.Append(DecideSeparator(previousLine, line));

            text.Append(line);
            previousLine = line;
        }

        return text.ToString().Trim();
    }

    /// <summary>A line that goes on in lower case continues the sentence before it.</summary>
    private static string DecideSeparator(string previousLine, string line)
    {
        var isContinuation = previousLine.Length > 0 && line.Length > 0 && char.IsLower(line[0]);
        if (!isContinuation) return "\n";

        return previousLine.EndsWith(Hyphen) ? string.Empty : " ";
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex Digits();
}

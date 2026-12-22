using System.Text;

namespace Ragtime.Api.Documents;

/// <summary>Collects blocks of text, separated by blank lines, and stops as soon as there is too much.</summary>
internal sealed class ExtractedText(int maxCharacters)
{
    private const string BlockSeparator = "\n\n";
    private readonly StringBuilder _text = new();

    public void AddBlock(string block)
    {
        if (string.IsNullOrWhiteSpace(block)) return;

        if (_text.Length > 0) _text.Append(BlockSeparator);
        _text.Append(block.Trim());

        if (_text.Length > maxCharacters) throw new ExtractionException(DocumentFailureCodes.DocumentTooLong);
    }

    public override string ToString() => _text.ToString();
}

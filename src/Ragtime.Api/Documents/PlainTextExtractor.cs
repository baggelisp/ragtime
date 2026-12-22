using System.Text;

namespace Ragtime.Api.Documents;

/// <summary>Markdown and plain text: UTF-8, or UTF-16 when a byte order mark says so.</summary>
internal static class PlainTextExtractor
{
    private static readonly Encoding[] MarkedEncodings =
    [
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: true, throwOnInvalidBytes: true),
        new UnicodeEncoding(bigEndian: false, byteOrderMark: true, throwOnInvalidBytes: true),
        new UnicodeEncoding(bigEndian: true, byteOrderMark: true, throwOnInvalidBytes: true),
    ];

    private static readonly Encoding UnmarkedEncoding = MarkedEncodings[0];

    public static bool IsText(byte[] bytes) => DecodeOrNull(bytes) is not null;

    public static string Extract(byte[] bytes, ExtractionLimits limits) =>
        DecodeOrNull(bytes) ?? throw new ExtractionException(DocumentFailureCodes.FileUnreadable);

    private static string? DecodeOrNull(byte[] bytes)
    {
        var markedEncoding = MarkedEncodings.FirstOrDefault(
            encoding => bytes.AsSpan().StartsWith(encoding.Preamble));
        var encoding = markedEncoding ?? UnmarkedEncoding;
        var preambleLength = markedEncoding?.Preamble.Length ?? 0;

        try
        {
            var text = encoding.GetString(bytes, preambleLength, bytes.Length - preambleLength);

            return text.Any(IsBinaryCharacter) ? null : text;
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    private static bool IsBinaryCharacter(char character) =>
        char.IsControl(character) && character is not ('\t' or '\n' or '\r' or '\f');
}

namespace Ragtime.Api.Chat;

/// <summary>Shortens long text, ending it with an ellipsis that counts towards the limit.</summary>
public static class TextCut
{
    private const string Ellipsis = "…";

    public static string ToLength(string text, int maxLength)
    {
        if (text.Length <= maxLength) return text;

        var length = maxLength - Ellipsis.Length;

        // Cutting between the two halves of a surrogate pair would leave an invalid character.
        if (char.IsHighSurrogate(text[length - 1])) length--;

        return string.Concat(text.AsSpan(0, length), Ellipsis);
    }
}

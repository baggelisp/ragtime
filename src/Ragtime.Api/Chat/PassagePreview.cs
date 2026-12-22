namespace Ragtime.Api.Chat;

/// <summary>The start of a passage, short enough to travel with a citation.</summary>
public static class PassagePreview
{
    public const int MaxLength = 300;
    private const string Ellipsis = "…";

    public static string Create(string text)
    {
        if (text.Length <= MaxLength) return text;

        var length = MaxLength - Ellipsis.Length;

        // Cutting between the two halves of a surrogate pair would leave an invalid character.
        if (char.IsHighSurrogate(text[length - 1])) length--;

        return string.Concat(text.AsSpan(0, length), Ellipsis);
    }
}

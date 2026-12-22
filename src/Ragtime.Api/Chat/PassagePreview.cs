namespace Ragtime.Api.Chat;

/// <summary>The start of a passage, short enough to travel with a citation.</summary>
public static class PassagePreview
{
    public const int MaxLength = 300;

    public static string Create(string text) => TextCut.ToLength(text, MaxLength);
}

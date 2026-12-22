using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Documents;

internal static class DocumentName
{
    private static readonly char[] PathSeparators = ['/', '\\'];

    /// <summary>The last path segment without control characters, short enough to store, extension kept.</summary>
    public static string Clean(string fileName)
    {
        var segment = fileName[(fileName.LastIndexOfAny(PathSeparators) + 1)..];
        var name = new string([.. segment.Where(character => !char.IsControl(character))]).Trim();
        if (name.Length <= Document.NameMaxLength) return name;

        var extension = Path.GetExtension(name);
        if (extension.Length >= Document.NameMaxLength) extension = string.Empty;

        var length = Document.NameMaxLength - extension.Length;
        if (char.IsHighSurrogate(name[length - 1])) length--;

        return name[..length] + extension;
    }
}

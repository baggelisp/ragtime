using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Collections;

internal static class CollectionName
{
    /// <summary>Uploads that name no collection go here. The front end recognises it by exactly this name.</summary>
    public const string Default = "My documents";

    public const string Sample = "EU AI Act";

    /// <summary>The name as it is stored, or null when it cannot be one.</summary>
    public static string? DecideNameOrNull(string? requested)
    {
        var name = requested?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > Collection.NameMaxLength || name.Any(char.IsControl))
        {
            return null;
        }

        return string.Equals(name, Default, StringComparison.OrdinalIgnoreCase) ? Default : name;
    }
}

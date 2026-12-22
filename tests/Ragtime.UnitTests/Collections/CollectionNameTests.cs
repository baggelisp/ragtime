using Ragtime.Api.Collections;

namespace Ragtime.UnitTests.Collections;

public sealed class CollectionNameTests
{
    [Theory]
    [InlineData("  Reports  ", "Reports")]
    [InlineData("Άρθρα 2026", "Άρθρα 2026")]
    [InlineData(" MY documents ", "My documents")]
    public void Trims_a_name_and_spells_the_default_one_exactly(string requested, string expected) =>
        Assert.Equal(expected, CollectionName.DecideNameOrNull(requested));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a\nb")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public void Refuses_an_empty_long_or_multi_line_name(string? requested) =>
        Assert.Null(CollectionName.DecideNameOrNull(requested));
}

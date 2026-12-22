using Ragtime.Api.Chat;

namespace Ragtime.UnitTests.Chat;

public sealed class CitationParserTests
{
    private const int PassageCount = 5;

    [Theory]
    [InlineData("The law applies [1].", new[] { 1 })]
    [InlineData("Both say so [1, 2].", new[] { 1, 2 })]
    [InlineData("Both say so [1,2].", new[] { 1, 2 })]
    [InlineData("Both say so [1][2].", new[] { 1, 2 })]
    [InlineData("First [3], then [1], then [3] again.", new[] { 3, 1 })]
    public void Lists_cited_numbers_once_in_order_of_first_use(string answer, int[] expected) =>
        Assert.Equal(expected, CitationParser.Parse(answer, PassageCount));

    [Theory]
    [InlineData("No sources here.")]
    [InlineData("Out of range [0] [6] [2026] [99999999999999999999].")]
    [InlineData("Not citations [a] [1.5] [] [-1] 1.")]
    public void Ignores_numbers_without_a_passage(string answer) =>
        Assert.Empty(CitationParser.Parse(answer, PassageCount));

    [Fact]
    public void Keeps_the_valid_numbers_of_a_mixed_group() =>
        Assert.Equal([2], CitationParser.Parse("See [9, 2].", PassageCount));

    [Theory]
    [InlineData("It applies [1].", "It applies.")]
    [InlineData("Both say so [1, 2][3] here.", "Both say so here.")]
    [InlineData("Old numbers [12] go too.\n- [2] Item", "Old numbers go too.\n- Item")]
    [InlineData("Keep [a] and 1.", "Keep [a] and 1.")]
    public void Removes_the_citation_markers(string answer, string expected) =>
        Assert.Equal(expected, CitationParser.Remove(answer));
}

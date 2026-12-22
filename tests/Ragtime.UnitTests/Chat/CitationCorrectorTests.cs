using System.Text;
using Ragtime.Api.Chat;

namespace Ragtime.UnitTests.Chat;

public sealed class CitationCorrectorTests
{
    private static readonly Passage[] Passages =
    [
        Create("Providers shall keep the technical documentation for ten years after the system was sold."),
        Create("Deployers of a system that makes a deep fake shall disclose that the content is artificial."),
        Create("Αυτός ο κανονισμός εφαρμόζεται από τις 2 Αυγούστου 2026 σε όλα τα κράτη μέλη."),
    ];

    [Theory]
    [InlineData("Deployers shall disclose that the content is artificial [1].",
        "Deployers shall disclose that the content is artificial [2].")]
    [InlineData("Deployers shall disclose that the content is artificial [56].",
        "Deployers shall disclose that the content is artificial [2].")]
    [InlineData("Deployers shall disclose that the content is artificial [1, 3].",
        "Deployers shall disclose that the content is artificial [2].")]
    [InlineData("Ο κανονισμός εφαρμόζεται από τις 2 Αυγούστου 2026 [1].",
        "Ο κανονισμός εφαρμόζεται από τις 2 Αυγούστου 2026 [3].")]
    [InlineData("* KEEP the technical\ndocumentation for ten years after the system was sold [1].\n* Deployers of a system "
        + "that makes a deep fake shall disclose it [1].",
        "* KEEP the technical\ndocumentation for ten years after the system was sold [1].\n* Deployers of a system "
        + "that makes a deep fake shall disclose it [2].")]
    public void Points_a_claim_at_the_passage_it_was_taken_from(string answer, string expected) =>
        Assert.Equal(expected, Correct(answer));

    [Theory]
    [InlineData("Deployers shall disclose that the content is artificial [2].")]
    [InlineData("Deployers shall disclose that the content is artificial [2, 3].")]
    [InlineData("Whoever publishes such a video has to tell people that it is not real [1].")]
    [InlineData("Ten years [2].")]
    [InlineData("Use an array[0] or a [link] and leave [this open")]
    [InlineData("Deployers shall disclose that the content is artificial [2][1].")]
    public void Leaves_everything_else_as_it_was_written(string answer) => Assert.Equal(answer, Correct(answer));

    [Fact]
    public void Keeps_a_number_whose_passage_repeats_the_same_words()
    {
        Passage[] overlapping = [Passages[1], Create("Before. " + Passages[1].Text + " After.")];

        Assert.Equal(
            "Deployers shall disclose that the content is artificial [2].",
            Correct("Deployers shall disclose that the content is artificial [2].", overlapping));
    }

    [Fact]
    public void Passes_words_on_at_once_and_holds_back_only_a_marker()
    {
        var corrector = new CitationCorrector(Passages);

        Assert.Equal("Deployers shall disclose that the content is artificial", corrector.Push(
            "Deployers shall disclose that the content is artificial"));
        Assert.Equal(" ", corrector.Push(" ["));
        Assert.Equal(string.Empty, corrector.Push("1"));
        Assert.Equal("[2].", corrector.Push("]."));
        Assert.Equal(string.Empty, corrector.Finish());
    }

    /// <summary>Fed one character at a time, because a marker can arrive in any number of pieces.</summary>
    private static string Correct(string answer, Passage[]? passages = null)
    {
        var corrector = new CitationCorrector(passages ?? Passages);
        var corrected = new StringBuilder();
        foreach (var character in answer) corrected.Append(corrector.Push(character.ToString()));

        return corrected.Append(corrector.Finish()).ToString();
    }

    private static Passage Create(string text) => new(Guid.NewGuid(), "act.pdf", Guid.NewGuid(), text);
}

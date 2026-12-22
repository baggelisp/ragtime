using Ragtime.Api.Chat;

namespace Ragtime.UnitTests.Chat;

public sealed class PassagePreviewTests
{
    [Fact]
    public void Keeps_a_short_passage_as_it_is()
    {
        var text = new string('a', PassagePreview.MaxLength);

        Assert.Equal(text, PassagePreview.Create(text));
    }

    [Fact]
    public void Cuts_a_long_passage_to_the_limit_with_an_ellipsis() =>
        Assert.Equal(
            new string('a', PassagePreview.MaxLength - 1) + "…",
            PassagePreview.Create(new string('a', PassagePreview.MaxLength + 1)));

    [Fact]
    public void Never_splits_a_character_in_two()
    {
        var start = new string('a', PassagePreview.MaxLength - 2);

        Assert.Equal(start + "…", PassagePreview.Create(start + "😀 and more"));
    }
}

using Ragtime.Api.Chat;

namespace Ragtime.UnitTests.Chat;

public sealed class TextCutTests
{
    [Fact]
    public void Keeps_text_within_the_limit() => Assert.Equal("abcd", TextCut.ToLength("abcd", 4));

    [Fact]
    public void Cuts_longer_text_to_the_limit_with_an_ellipsis() =>
        Assert.Equal("abc…", TextCut.ToLength("abcde", 4));
}

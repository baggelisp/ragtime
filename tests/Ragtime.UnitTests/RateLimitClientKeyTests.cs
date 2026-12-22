using System.Net;
using Ragtime.Api.Http;

namespace Ragtime.UnitTests;

public sealed class RateLimitClientKeyTests
{
    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7", true)]
    [InlineData("203.0.113.7", "::ffff:203.0.113.7", true)]
    [InlineData("203.0.113.7", "203.0.113.8", false)]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:2:ffff::9", true)]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:3::1", false)]
    public void Recognises_the_same_client(string first, string second, bool isSameClient)
    {
        var firstKey = RateLimitExtensions.DecideClientKey(IPAddress.Parse(first));
        var secondKey = RateLimitExtensions.DecideClientKey(IPAddress.Parse(second));

        Assert.Equal(isSameClient, firstKey == secondKey);
    }

    [Fact]
    public void Groups_unknown_addresses() => Assert.Equal("unknown", RateLimitExtensions.DecideClientKey(null));
}

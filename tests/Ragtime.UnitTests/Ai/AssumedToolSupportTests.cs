using Ragtime.Api.Ai;

namespace Ragtime.UnitTests.Ai;

public sealed class AssumedToolSupportTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData(false, false)]
    public async Task Takes_the_setting_and_assumes_tools_without_it(bool? setting, bool expected)
    {
        var options = new AiOptions
        {
            Provider = AiProvider.OpenAICompatible,
            ChatModel = "chat",
            EmbeddingModel = "embedding",
        };
        if (setting is { } supportsTools) options.SupportsTools = supportsTools;

        var support = new AssumedToolSupport(AiSettings.From(options));

        Assert.Equal(expected, await support.IsSupportedAsync(TestContext.Current.CancellationToken));
    }
}

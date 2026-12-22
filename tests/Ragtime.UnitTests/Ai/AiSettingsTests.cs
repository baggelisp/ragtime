using Ragtime.Api.Ai;

namespace Ragtime.UnitTests.Ai;

public sealed class AiSettingsTests
{
    [Fact]
    public void Runs_on_a_local_Ollama_without_any_configuration()
    {
        var settings = AiSettings.From(new AiOptions());

        Assert.Equal(AiProvider.Ollama, settings.Provider);
        Assert.Equal(new Uri("http://localhost:11434"), settings.Endpoint);
        Assert.NotEmpty(settings.ChatModel);
        Assert.NotEmpty(settings.EmbeddingModel);
    }

    [Fact]
    public void Configured_values_win_over_the_provider_defaults()
    {
        var settings = AiSettings.From(new AiOptions
        {
            Provider = AiProvider.AzureOpenAI,
            Endpoint = new Uri("https://example.openai.azure.com"),
            ChatModel = "my-deployment",
        });

        Assert.Equal("my-deployment", settings.ChatModel);
        Assert.Equal("text-embedding-3-small", settings.EmbeddingModel);
    }

    [Theory]
    [InlineData(AiProvider.AzureOpenAI, "Ai:Endpoint")]
    [InlineData(AiProvider.OpenAICompatible, "Ai:ChatModel")]
    public void Names_the_missing_setting(AiProvider provider, string setting)
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => AiSettings.From(new AiOptions { Provider = provider }));

        Assert.Contains(setting, exception.Message);
    }

    [Fact]
    public void Treats_a_blank_api_key_as_absent()
    {
        Assert.Null(AiSettings.From(new AiOptions { ApiKey = " " }).ApiKey);
    }
}

using Microsoft.Extensions.Configuration;

namespace Ragtime.AppHost;

/// <summary>
/// Decides which model server the API talks to. Settings under "Ai" win. Without them, an Ollama that already runs
/// on this machine is used, because it can reach the GPU. The last resort is an Ollama container.
/// </summary>
internal static class ModelServerExtensions
{
    private const string SettingsSection = "Ai";
    private const string EndpointSetting = "Ai:Endpoint";
    private const string ProviderSetting = "Ai:Provider";
    private const string EndpointVariable = "Ai__Endpoint";
    private const string LocalOllama = "http://localhost:11434";
    private const string OllamaImage = "ollama/ollama";
    private const string OllamaTag = "0.40.24";
    private const string OllamaModelsPath = "/root/.ollama";
    private const string OllamaProvider = "Ollama";
    private const int OllamaPort = 11434;
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(1);

    public static async Task WithModelServerAsync<TResource>(this IResourceBuilder<TResource> api)
        where TResource : IResourceWithEnvironment, IResourceWithWaitSupport
    {
        var configuration = api.ApplicationBuilder.Configuration;

        foreach (var setting in configuration.GetSection(SettingsSection).GetChildren())
        {
            api.WithEnvironment($"{SettingsSection}__{setting.Key}", setting.Value);
        }

        if (IsModelServerConfigured(configuration)) return;

        if (await IsOllamaRunningAsync())
        {
            api.WithEnvironment(EndpointVariable, LocalOllama);
            return;
        }

        var ollama = api.ApplicationBuilder.AddContainer("ollama", OllamaImage, OllamaTag)
            .WithVolume("ragtime-ollama", OllamaModelsPath)
            .WithHttpEndpoint(targetPort: OllamaPort, name: "http")
            .WithHttpHealthCheck("/")
            .WithLifetime(ContainerLifetime.Persistent);

        api.WithEnvironment(EndpointVariable, ollama.GetEndpoint("http")).WaitFor(ollama);
    }

    private static bool IsModelServerConfigured(IConfiguration configuration)
    {
        if (!string.IsNullOrWhiteSpace(configuration[EndpointSetting])) return true;

        var provider = configuration[ProviderSetting];

        return provider is not null && !provider.Equals(OllamaProvider, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<bool> IsOllamaRunningAsync()
    {
        using var client = new HttpClient { Timeout = ProbeTimeout };

        try
        {
            using var response = await client.GetAsync(LocalOllama);
            return response.IsSuccessStatusCode;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }
}

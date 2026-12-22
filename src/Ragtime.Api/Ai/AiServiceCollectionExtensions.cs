using System.ClientModel;
using System.ClientModel.Primitives;
using Azure.Identity;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OllamaSharp;
using OllamaSharp.Models;
using OpenAI;
using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Ai;

public static class AiServiceCollectionExtensions
{
    private const string AzureTokenScope = "https://cognitiveservices.azure.com/.default";
    private const string AzureV1Path = "openai/v1/";
    private const string UnusedApiKey = "not-needed";
    private const float OllamaTemperature = 0.1f;
    private const string OllamaTruncateProperty = "truncate";
    private static readonly TimeSpan OllamaTimeout = TimeSpan.FromMinutes(10);

    /// <summary>Registers <see cref="IChatClient"/> and the embedding generator for the configured provider.</summary>
    public static IHostApplicationBuilder AddRagtimeAi(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<AiOptions>()
            .BindConfiguration(AiOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        builder.Services.AddSingleton(provider =>
            AiSettings.From(provider.GetRequiredService<IOptions<AiOptions>>().Value));
        builder.Services.AddSingleton<AiReadiness>();

        var provider = builder.Configuration.GetSection(AiOptions.SectionName).Get<AiOptions>()?.Provider
            ?? AiProvider.Ollama;

        if (provider == AiProvider.Ollama)
        {
            AddOllama(builder.Services);
        }
        else
        {
            AddOpenAI(builder.Services);
        }

        return builder;
    }

    private static void AddOllama(IServiceCollection services)
    {
        services.AddSingleton<IOllamaApiClient>(provider => new OllamaApiClient(new HttpClient
        {
            BaseAddress = provider.GetRequiredService<AiSettings>().Endpoint,
            Timeout = OllamaTimeout,
        }));
        services.AddHostedService<OllamaModelProvisioner>();
        services.AddSingleton<IToolSupport, OllamaToolSupport>();

        services
            .AddChatClient(provider => (IChatClient)CreateOllamaClient(provider, settings => settings.ChatModel))
            .Use((client, provider) => new ConfigureOptionsChatClient(
                client,
                options => ApplyOllamaDefaults(provider.GetRequiredService<AiSettings>(), options)))
            .UseOpenTelemetry();
        services
            .AddEmbeddingGenerator(provider =>
                (IEmbeddingGenerator<string, Embedding<float>>)CreateOllamaClient(
                    provider,
                    settings => settings.EmbeddingModel))
            // Chunks are measured with another tokenizer than the model's. embeddinggemma takes 2048 tokens, so a
            // full chunk in some languages can be too long. Then only its end is left out of the vector.
            .ConfigureOptions(options =>
                (options.AdditionalProperties ??= [])[OllamaTruncateProperty] = true)
            .Use(generator => new PaddedEmbeddingGenerator(generator, Chunk.EmbeddingDimensions))
            .UseOpenTelemetry();
    }

    private static void AddOpenAI(IServiceCollection services)
    {
        services.AddSingleton(provider => CreateOpenAIClient(provider.GetRequiredService<AiSettings>()));
        services.AddHostedService<HostedModelReadiness>();
        services.AddSingleton<IToolSupport, AssumedToolSupport>();

        services
            .AddChatClient(provider => provider.GetRequiredService<OpenAIClient>()
                .GetChatClient(provider.GetRequiredService<AiSettings>().ChatModel)
                .AsIChatClient())
            .Use((client, provider) => new ConfigureOptionsChatClient(
                client,
                options => options.MaxOutputTokens ??= provider.GetRequiredService<AiSettings>().MaxOutputTokens))
            .UseOpenTelemetry();
        services
            .AddEmbeddingGenerator(provider => provider.GetRequiredService<OpenAIClient>()
                .GetEmbeddingClient(provider.GetRequiredService<AiSettings>().EmbeddingModel)
                .AsIEmbeddingGenerator())
            .Use(generator => new PaddedEmbeddingGenerator(generator, Chunk.EmbeddingDimensions))
            .UseOpenTelemetry();
    }

    private static OllamaApiClient CreateOllamaClient(IServiceProvider provider, Func<AiSettings, string> selectModel)
    {
        var settings = provider.GetRequiredService<AiSettings>();
        var httpClient = new HttpClient { BaseAddress = settings.Endpoint, Timeout = OllamaTimeout };

        return new OllamaApiClient(httpClient, selectModel(settings));
    }

    private static void ApplyOllamaDefaults(AiSettings settings, ChatOptions options)
    {
        options.MaxOutputTokens ??= settings.MaxOutputTokens;
        options.Temperature ??= OllamaTemperature;
        options.AddOllamaOption(OllamaOption.NumCtx, settings.OllamaContextTokens);
    }

    private static OpenAIClient CreateOpenAIClient(AiSettings settings)
    {
        var options = new OpenAIClientOptions { Endpoint = DecideOpenAIEndpoint(settings) };

        if (settings.ApiKey is not null) return new OpenAIClient(new ApiKeyCredential(settings.ApiKey), options);

        if (settings.Provider == AiProvider.AzureOpenAI)
        {
#pragma warning disable OPENAI001 // The token constructor is still marked as experimental.
            return new OpenAIClient(
                new BearerTokenPolicy(new DefaultAzureCredential(), AzureTokenScope),
                options);
#pragma warning restore OPENAI001
        }

        // Local servers ignore the key, but the client insists on one.
        return new OpenAIClient(new ApiKeyCredential(UnusedApiKey), options);
    }

    private static Uri DecideOpenAIEndpoint(AiSettings settings)
    {
        if (settings.Provider != AiProvider.AzureOpenAI) return settings.Endpoint;

        if (settings.Endpoint.AbsolutePath.Contains(AzureV1Path.TrimEnd('/'))) return settings.Endpoint;

        return new Uri(settings.Endpoint, "/" + AzureV1Path);
    }
}

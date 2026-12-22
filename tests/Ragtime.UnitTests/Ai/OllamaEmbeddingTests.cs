using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ragtime.Api.Ai;

namespace Ragtime.UnitTests.Ai;

public sealed class OllamaEmbeddingTests
{
    [Fact]
    public async Task Asks_Ollama_to_truncate_input_that_is_too_long_for_the_model()
    {
        using var listener = new HttpListener();
        var address = $"http://127.0.0.1:{FindFreePort()}/";
        listener.Prefixes.Add(address);
        listener.Start();
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration["Ai:Endpoint"] = address;
        builder.AddRagtimeAi();
        using var host = builder.Build();
        var generator = host.Services.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();

        var embedding = generator.GenerateVectorAsync("text", cancellationToken: TestContext.Current.CancellationToken);
        var context = await listener.GetContextAsync().WaitAsync(TestContext.Current.CancellationToken);
        using var request = await JsonDocument.ParseAsync(
            context.Request.InputStream,
            cancellationToken: TestContext.Current.CancellationToken);
        context.Response.ContentType = "application/json";
        await context.Response.OutputStream.WriteAsync(
            "{\"embeddings\":[[1,0]]}"u8.ToArray(),
            TestContext.Current.CancellationToken);
        context.Response.Close();
        await embedding;

        Assert.True(request.RootElement.GetProperty("truncate").GetBoolean());
    }

    private static int FindFreePort()
    {
        using var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();

        return ((IPEndPoint)socket.LocalEndpoint).Port;
    }
}

using System.Net;
using System.Text;
using OllamaSharp;
using Ragtime.Api.Ai;

namespace Ragtime.UnitTests.Ai;

public sealed class OllamaToolSupportTests
{
    [Theory]
    [InlineData("[\"completion\",\"tools\"]", true)]
    [InlineData("[\"completion\"]", false)]
    [InlineData("null", false)]
    public async Task Reads_the_capabilities_Ollama_lists_and_asks_once(string capabilities, bool expected)
    {
        var handler = new ShowHandler($"{{\"capabilities\":{capabilities}}}");
        var support = CreateSupport(handler);

        Assert.Equal(expected, await support.IsSupportedAsync(TestContext.Current.CancellationToken));
        Assert.Equal(expected, await support.IsSupportedAsync(TestContext.Current.CancellationToken));

        Assert.Equal("/api/show", Assert.Single(handler.Paths));
    }

    [Fact]
    public async Task Asks_again_after_a_failure()
    {
        var handler = new ShowHandler("{\"capabilities\":[\"tools\"]}") { Status = HttpStatusCode.InternalServerError };
        var support = CreateSupport(handler);

        await Assert.ThrowsAnyAsync<Exception>(
            () => support.IsSupportedAsync(TestContext.Current.CancellationToken));
        handler.Status = HttpStatusCode.OK;

        Assert.True(await support.IsSupportedAsync(TestContext.Current.CancellationToken));
    }

    private static OllamaToolSupport CreateSupport(ShowHandler handler) => new(
        new OllamaApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://ollama.test") }),
        AiSettings.From(new AiOptions()));

    private sealed class ShowHandler(string body) : HttpMessageHandler
    {
        public List<string> Paths { get; } = [];

        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Paths.Add(request.RequestUri!.AbsolutePath);

            return Task.FromResult(new HttpResponseMessage(Status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }
}

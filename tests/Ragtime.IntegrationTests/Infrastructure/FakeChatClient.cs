using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Ragtime.IntegrationTests.Infrastructure;

/// <summary>Streams a scripted answer word by word and records what it was asked.</summary>
public sealed class FakeChatClient : IChatClient
{
    public const int PromptTokens = 100;
    public const int CompletionTokens = 20;

    public string Answer { get; set; } = "A scripted answer [1].";

    public Exception? Failure { get; set; }

    public List<IReadOnlyList<ChatMessage>> Requests { get; } = [];

    public List<ChatOptions?> Options { get; } = [];

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        await GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Requests.Add([.. messages]);
        Options.Add(options);

        foreach (var word in Answer.Split(' ').Select((word, index) => index == 0 ? word : " " + word))
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return new ChatResponseUpdate(ChatRole.Assistant, word);
        }

        if (Failure is not null) throw Failure;

        yield return new ChatResponseUpdate(
            ChatRole.Assistant,
            [new UsageContent(new UsageDetails
            {
                InputTokenCount = PromptTokens,
                OutputTokenCount = CompletionTokens,
            })]);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}

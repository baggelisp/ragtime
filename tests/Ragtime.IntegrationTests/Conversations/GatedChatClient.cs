using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Ragtime.IntegrationTests.Conversations;

/// <summary>Starts every answer, then holds it until the expected number have started and the gate is open.</summary>
internal sealed class GatedChatClient(int expectedAnswers) : IChatClient
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private readonly TaskCompletionSource _allStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _started;

    public Task AllStarted => _allStarted.Task.WaitAsync(Patience);

    public void Open() => _gate.TrySetResult();

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        yield return new ChatResponseUpdate(ChatRole.Assistant, "Held");
        if (Interlocked.Increment(ref _started) == expectedAnswers) _allStarted.TrySetResult();
        await _gate.Task.WaitAsync(Patience, cancellationToken);
        yield return new ChatResponseUpdate(ChatRole.Assistant, " answer [1].");
    }

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}

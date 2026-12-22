namespace Ragtime.Api.Documents;

/// <summary>Completes once the samples have been seeded after a start, whether or not that worked.</summary>
internal sealed class SampleSeedingSignal
{
    private readonly TaskCompletionSource _completed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Completed => _completed.Task;

    public void MarkCompleted() => _completed.TrySetResult();
}

using Ragtime.Api.Chat;

namespace Ragtime.Api.Agent;

/// <summary>
/// The passages a turn has shown the model. Each keeps one number however often it is found, which is the number the
/// answer cites it by.
/// </summary>
internal sealed class TurnPassages
{
    private readonly List<Passage> _passages = [];

    public IReadOnlyList<Passage> All => _passages;

    /// <summary>Null when the passage has not been shown yet.</summary>
    public int? FindNumberOrNull(Guid chunkId)
    {
        var position = _passages.FindIndex(passage => passage.ChunkId == chunkId);

        return position < 0 ? null : position + 1;
    }

    public int Add(Passage passage)
    {
        _passages.Add(passage);

        return _passages.Count;
    }
}

namespace Ragtime.Api.Ai;

/// <summary>Whether the chat model can call tools, which agent mode needs.</summary>
public interface IToolSupport
{
    Task<bool> IsSupportedAsync(CancellationToken cancellationToken);
}

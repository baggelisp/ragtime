namespace Ragtime.Api.Sessions;

/// <summary>The anonymous visitor behind the current request.</summary>
public interface IVisitorSession
{
    Guid Id { get; }
}

namespace Ragtime.Api.Sessions;

internal sealed class VisitorSession : IVisitorSession
{
    private Guid? _id;

    public Guid Id
    {
        get => _id ?? throw new InvalidOperationException("The visitor session middleware has not run.");
        set => _id = value;
    }
}

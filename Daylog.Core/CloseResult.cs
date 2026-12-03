namespace Daylog.Core;

public abstract record CloseResult
{
    public sealed record Success(LogEntry Entry) : CloseResult;
    public sealed record NotFound(int Id) : CloseResult;
    public sealed record NotADemand(LogEntry Entry) : CloseResult;
    public sealed record AlreadyClosed(LogEntry Entry) : CloseResult;
}

public abstract record EditResult
{
    public sealed record Success(LogEntry Entry) : EditResult;
    public sealed record NotFound(int Id) : EditResult;
}

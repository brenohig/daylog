namespace Daylog.Core;

public sealed class LogEntry
{
    public int Id { get; set; }
    public EntryKind Kind { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public string? CloseNote { get; set; }
}

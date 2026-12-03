namespace Daylog.Core;

public interface ILogStore
{
    IReadOnlyList<LogEntry> List();
    LogEntry Add(EntryKind kind, string message);
    CloseResult Close(int id, string? note);
    EditResult Edit(int id, string message);
    LogEntry? RemoveLast();
}

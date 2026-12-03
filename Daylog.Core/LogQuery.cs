namespace Daylog.Core;

public sealed record LogQuery(
    int? Days = null,
    DateOnly? Day = null,
    string? Text = null,
    bool Today = false,
    EntryKind? Kind = null,
    bool OpenOnly = false)
{
    public static LogQuery All { get; } = new();
}

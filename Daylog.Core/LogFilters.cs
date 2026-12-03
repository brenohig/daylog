namespace Daylog.Core;

public static class LogFilters
{
    public static List<LogEntry> Apply(IReadOnlyList<LogEntry> entries, LogQuery query)
    {
        IEnumerable<LogEntry> result = entries;

        if (query.OpenOnly)
            result = result.Where(entry => entry.Kind == EntryKind.Demand && entry.ClosedAt is null);

        if (query.Kind is EntryKind kind)
            result = result.Where(entry => entry.Kind == kind);

        if (!string.IsNullOrWhiteSpace(query.Text))
        {
            var text = query.Text.Trim();
            result = result.Where(entry =>
                entry.Message.Contains(text, StringComparison.OrdinalIgnoreCase)
                || (entry.CloseNote?.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        result = result.Where(entry => InRange(entry, query));

        return result
            .OrderByDescending(entry => entry.CreatedAt)
            .ThenByDescending(entry => entry.Id)
            .ToList();
    }

    public static int OpenCount(IReadOnlyList<LogEntry> entries) =>
        entries.Count(entry => entry.Kind == EntryKind.Demand && entry.ClosedAt is null);

    private static bool InRange(LogEntry entry, LogQuery query)
    {
        var created = LocalDate(entry.CreatedAt);
        var closed = entry.ClosedAt is null ? (DateOnly?)null : LocalDate(entry.ClosedAt.Value);

        if (query.Day is DateOnly day)
            return created == day;

        if (query.Today)
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            return created == today || closed == today;
        }

        if (query.Days is int days)
        {
            var start = DateOnly.FromDateTime(DateTime.Now).AddDays(-(days - 1));
            return created >= start;
        }

        return true;
    }

    private static DateOnly LocalDate(DateTimeOffset timestamp) =>
        DateOnly.FromDateTime(timestamp.ToLocalTime().DateTime);
}

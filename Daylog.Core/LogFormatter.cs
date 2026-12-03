using System.Globalization;

namespace Daylog.Core;

public static class LogFormatter
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("pt-BR");
    private const int MessageWidth = 42;

    public static string EmptyStore() =>
        """
        nenhum registro ainda.

          daylog feita "o que eu terminei"
          daylog demanda "o que chegou"

        """;

    public static string FormatHistory(IReadOnlyList<LogEntry> entries, bool color = false)
    {
        if (entries.Count == 0)
            return "nada nesse período.\n";

        var ordered = entries
            .OrderByDescending(entry => entry.CreatedAt)
            .ThenByDescending(entry => entry.Id)
            .ToList();
        var idWidth = ordered.Max(entry => entry.Id).ToString().Length;
        var lines = new List<string>();
        DateOnly? currentDay = null;

        foreach (var entry in ordered)
        {
            var day = DateOnly.FromDateTime(entry.CreatedAt.ToLocalTime().DateTime);
            if (currentDay != day)
            {
                if (currentDay is not null)
                    lines.Add("");

                currentDay = day;
                lines.Add(Paint(Header(day), "1", color));
                lines.Add("");
            }

            lines.Add(FormatEntry(entry, idWidth, color));
        }

        return string.Join('\n', lines) + "\n";
    }

    public static string FormatToday(IReadOnlyList<LogEntry> entries, bool color = false)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var createdToday = entries
            .Where(entry => LocalDate(entry.CreatedAt) == today)
            .OrderByDescending(entry => entry.CreatedAt)
            .ThenByDescending(entry => entry.Id)
            .ToList();
        var closedEarlier = entries
            .Where(entry =>
                entry.ClosedAt is not null
                && LocalDate(entry.ClosedAt.Value) == today
                && LocalDate(entry.CreatedAt) != today)
            .OrderByDescending(entry => entry.ClosedAt)
            .ToList();

        if (createdToday.Count == 0 && closedEarlier.Count == 0)
            return "nada registrado hoje.\n";

        var idWidth = createdToday.Concat(closedEarlier).Max(entry => entry.Id).ToString().Length;
        var lines = new List<string>
        {
            Paint(Header(today), "1", color),
            ""
        };

        if (createdToday.Count == 0)
            lines.Add("nada novo hoje.");
        else
            lines.AddRange(createdToday.Select(entry => FormatEntry(entry, idWidth, color)));

        if (closedEarlier.Count > 0)
        {
            lines.Add("");
            lines.Add(Paint("fechei hoje", "1", color));
            lines.Add("");
            lines.AddRange(closedEarlier.Select(entry => FormatClosedEarlier(entry, idWidth, color)));
        }

        return string.Join('\n', lines) + "\n";
    }

    public static string FormatOpen(IReadOnlyList<LogEntry> entries, bool color = false)
    {
        var open = entries
            .Where(entry => entry.Kind == EntryKind.Demand && entry.ClosedAt is null)
            .OrderBy(entry => entry.CreatedAt)
            .ThenBy(entry => entry.Id)
            .ToList();

        if (open.Count == 0)
            return "nenhuma demanda aberta.\n";

        var idWidth = open.Max(entry => entry.Id).ToString().Length;
        var lines = new List<string>
        {
            Paint($"abertas ({open.Count})", "1", color),
            ""
        };

        foreach (var entry in open)
        {
            var local = entry.CreatedAt.ToLocalTime();
            var id = Paint(entry.Id.ToString().PadLeft(idWidth), "33", color);
            lines.Add($"  {id}  {local.ToString("dd/MM", Culture)}  {local:HH:mm}  {entry.Message}");
        }

        return string.Join('\n', lines) + "\n";
    }

    public static string FormatEntry(LogEntry entry, int idWidth, bool color)
    {
        var local = entry.CreatedAt.ToLocalTime();
        var id = Paint(entry.Id.ToString().PadLeft(idWidth), "33", color);
        var kind = Paint(EntryKinds.Label(entry.Kind).PadRight(7), KindColor(entry.Kind), color);
        var status = Status(entry, color);
        var prefix = $"  {id}  {local:HH:mm}  {kind}  ";

        if (status.Length == 0)
            return prefix + entry.Message;

        var gap = entry.Message.Length >= MessageWidth
            ? "  "
            : new string(' ', MessageWidth - entry.Message.Length + 2);

        return prefix + entry.Message + gap + status;
    }

    public static string WithOpenFooter(string body, int openCount)
    {
        if (openCount <= 0)
            return body;

        var word = openCount == 1 ? "demanda aberta" : "demandas abertas";
        return body + "\n" + $"{openCount} {word}. daylog abertas\n";
    }

    private static string FormatClosedEarlier(LogEntry entry, int idWidth, bool color)
    {
        var created = entry.CreatedAt.ToLocalTime();
        var id = Paint(entry.Id.ToString().PadLeft(idWidth), "33", color);
        var kind = Paint(EntryKinds.Label(entry.Kind).PadRight(7), KindColor(entry.Kind), color);
        var prefix = $"  {id}  {created.ToString("dd/MM", Culture)}  {kind}  ";
        var status = Status(entry, color);
        var gap = entry.Message.Length >= MessageWidth
            ? "  "
            : new string(' ', MessageWidth - entry.Message.Length + 2);

        return prefix + entry.Message + gap + status;
    }

    private static string Status(LogEntry entry, bool color)
    {
        if (entry.Kind != EntryKind.Demand)
            return "";

        if (entry.ClosedAt is null)
            return Paint("aberta", "33", color);

        var closed = entry.ClosedAt.Value.ToLocalTime().ToString("HH:mm", Culture);
        var label = Paint($"fechada {closed}", "32", color);
        if (string.IsNullOrWhiteSpace(entry.CloseNote))
            return label;

        return $"{label} — {entry.CloseNote}";
    }

    private static string Header(DateOnly day)
    {
        var date = day.ToDateTime(TimeOnly.MinValue);
        return date.ToString("dddd, d 'de' MMMM 'de' yyyy", Culture);
    }

    private static DateOnly LocalDate(DateTimeOffset timestamp) =>
        DateOnly.FromDateTime(timestamp.ToLocalTime().DateTime);

    private static string KindColor(EntryKind kind) => kind == EntryKind.Demand ? "34" : "32";

    private static string Paint(string text, string code, bool color) =>
        color ? $"\u001b[{code}m{text}\u001b[0m" : text;
}

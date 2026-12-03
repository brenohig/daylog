using System.Globalization;
using Daylog.Core;

var store = new JsonLogStore(LogPaths.Resolve());

try
{
    return Run(store, args);
}
catch (InvalidDataException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
catch (IOException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
catch (ArgumentException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 2;
}

static int Run(ILogStore store, string[] args)
{
    if (args.Length == 0)
        return PrintHistory(store, LogQuery.All);

    var command = args[0].ToLowerInvariant();
    var rest = args.Skip(1).ToArray();

    switch (command)
    {
        case "log":
            if (!TryParseLogQuery(rest, out var query, out var error))
                return Fail(error!);
            return PrintHistory(store, query);
        case "hoje":
        case "today":
            if (!TryParseLogQuery(rest, out var todayQuery, out var todayError))
                return Fail(todayError!);
            if (todayQuery.Day is not null || todayQuery.Days is not null)
                return Fail("hoje não combina com --day ou --days.");
            return PrintToday(store, todayQuery);
        case "feita":
        case "feito":
        case "add":
            return Add(store, EntryKind.Done, rest);
        case "demanda":
        case "demand":
            return Add(store, EntryKind.Demand, rest);
        case "done":
            return Close(store, rest);
        case "edit":
            return Edit(store, rest);
        case "undo":
            return Undo(store, rest);
        case "abertas":
        case "open":
            return PrintOpen(store, rest);
        case "help":
        case "--help":
        case "-h":
            Console.WriteLine(Help());
            return 0;
        default:
            return Fail($"não conheço o comando {command}.");
    }
}

static int PrintHistory(ILogStore store, LogQuery query)
{
    var all = store.List();
    if (all.Count == 0)
    {
        Console.Write(LogFormatter.EmptyStore());
        return 0;
    }

    var shown = LogFilters.Apply(all, query);
    var body = LogFormatter.FormatHistory(shown, UseColor());
    if (shown.Count > 0 && Scope(query) is string scope)
        body = scope + "\n" + body;

    Console.Write(LogFormatter.WithOpenFooter(body, LogFilters.OpenCount(all)));
    return 0;
}

static int PrintToday(ILogStore store, LogQuery query)
{
    var all = store.List();
    if (all.Count == 0)
    {
        Console.Write(LogFormatter.EmptyStore());
        return 0;
    }

    var source = LogFilters.Apply(all, new LogQuery(Text: query.Text));
    Console.Write(LogFormatter.WithOpenFooter(LogFormatter.FormatToday(source, UseColor()), LogFilters.OpenCount(all)));
    return 0;
}

static int PrintOpen(ILogStore store, string[] rest)
{
    if (rest.Any(arg => arg.StartsWith('-')))
        return Fail("uso: daylog abertas [texto]");

    var text = rest.Length == 0 ? null : string.Join(' ', rest);
    var entries = store.List();
    if (!string.IsNullOrWhiteSpace(text))
    {
        entries = entries
            .Where(entry => entry.Message.Contains(text, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    Console.Write(LogFormatter.FormatOpen(entries, UseColor()));
    return 0;
}

static int Add(ILogStore store, EntryKind kind, string[] rest)
{
    if (rest.Length == 0)
    {
        return Fail(kind == EntryKind.Demand
            ? "falta a demanda. exemplo: daylog demanda \"revisar o contrato\""
            : "falta a tarefa. exemplo: daylog feita \"corrigi o filtro\"");
    }

    var entry = store.Add(kind, string.Join(' ', rest));
    Console.WriteLine(LogFormatter.FormatEntry(entry, entry.Id.ToString().Length, UseColor()));
    return 0;
}

static int Close(ILogStore store, string[] rest)
{
    if (rest.Length == 0 || !int.TryParse(rest[0], out var id))
        return Fail("uso: daylog done <id>");

    var note = rest.Length > 1 ? string.Join(' ', rest.Skip(1)) : null;
    return store.Close(id, note) switch
    {
        CloseResult.Success success => PrintEntry(success.Entry),
        CloseResult.NotFound missing => Fail($"não achei a entrada {missing.Id}."),
        CloseResult.NotADemand done => Fail($"a entrada {done.Entry.Id} já é uma tarefa feita."),
        CloseResult.AlreadyClosed closed => Fail($"a demanda {closed.Entry.Id} já está fechada."),
        _ => Fail("não consegui fechar a demanda.")
    };
}

static int Edit(ILogStore store, string[] rest)
{
    if (rest.Length < 2 || !int.TryParse(rest[0], out var id))
        return Fail("uso: daylog edit <id> \"novo texto\"");

    return store.Edit(id, string.Join(' ', rest.Skip(1))) switch
    {
        EditResult.Success success => PrintEntry(success.Entry),
        EditResult.NotFound missing => Fail($"não achei a entrada {missing.Id}."),
        _ => Fail("não consegui editar a entrada.")
    };
}

static int Undo(ILogStore store, string[] rest)
{
    if (rest.Length > 0)
        return Fail("uso: daylog undo");

    var removed = store.RemoveLast();
    if (removed is null)
        return Fail("não há registro para desfazer.");

    Console.WriteLine("desfeita");
    Console.WriteLine(LogFormatter.FormatEntry(removed, removed.Id.ToString().Length, UseColor()));
    return 0;
}

static int PrintEntry(LogEntry entry)
{
    Console.WriteLine(LogFormatter.FormatEntry(entry, entry.Id.ToString().Length, UseColor()));
    return 0;
}

static bool TryParseLogQuery(string[] args, out LogQuery query, out string? error)
{
    int? days = null;
    DateOnly? day = null;
    var text = new List<string>();

    for (var i = 0; i < args.Length; i++)
    {
        var arg = args[i];
        if (arg == "--days")
        {
            if (i + 1 >= args.Length || !int.TryParse(args[++i], NumberStyles.None, CultureInfo.InvariantCulture, out var count) || count <= 0)
            {
                query = LogQuery.All;
                error = "--days precisa de um número maior que zero.";
                return false;
            }

            days = count;
            continue;
        }

        if (arg == "--day")
        {
            if (i + 1 >= args.Length || !DateOnly.TryParseExact(args[++i], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                query = LogQuery.All;
                error = "--day precisa de uma data. exemplo: 2026-12-03.";
                return false;
            }

            day = parsed;
            continue;
        }

        if (arg.StartsWith('-'))
        {
            query = LogQuery.All;
            error = $"não conheço a opção {arg}.";
            return false;
        }

        text.Add(arg);
    }

    if (days is not null && day is not null)
    {
        query = LogQuery.All;
        error = "usa --day ou --days.";
        return false;
    }

    query = new LogQuery(days, day, text.Count == 0 ? null : string.Join(' ', text));
    error = null;
    return true;
}

static string? Scope(LogQuery query)
{
    if (query.Day is DateOnly day)
        return $"dia {day:yyyy-MM-dd}";

    if (query.Days is int days)
        return days == 1 ? "último dia" : $"últimos {days} dias";

    return null;
}

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    Console.Error.WriteLine("daylog --help");
    return 2;
}

static bool UseColor() =>
    !Console.IsOutputRedirected && Environment.GetEnvironmentVariable("NO_COLOR") is null;

static string Help() =>
    $"""
    daylog — demandas e tarefas do dia, em ordem

      daylog                              histórico
      daylog hoje                         o que aconteceu hoje
      daylog log --days 7
      daylog log --day 2026-12-03
      daylog log pagamento                filtra pelo texto

      daylog feita "o que eu terminei"    também: feito, add
      daylog demanda "o que chegou"       também: demand
      daylog done <id>                    fecha uma demanda
      daylog done <id> "nota curta"
      daylog edit <id> "novo texto"
      daylog undo                         desfaz o último registro
      daylog abertas                      também: open

    registros em {LogPaths.Resolve()}
    """;

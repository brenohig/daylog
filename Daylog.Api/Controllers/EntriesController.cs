using System.Text.Json;
using Daylog.Api.Models.Entries;
using Daylog.Core;
using Microsoft.AspNetCore.Mvc;

namespace Daylog.Api.Controllers;

[ApiController]
[Route("api/entries")]
public class EntriesController : ControllerBase
{
    private readonly ILogStore _store;

    public EntriesController(ILogStore store)
    {
        _store = store;
    }

    [HttpGet]
    public ActionResult<IEnumerable<LogEntry>> GetAll(
        [FromQuery] string? kind,
        [FromQuery] DateOnly? day,
        [FromQuery] string? q,
        [FromQuery] bool open = false)
    {
        if (!TryParseKind(kind, out var parsedKind, out var error))
            return BadRequest(new { message = error });

        if (open && parsedKind == EntryKind.Done)
            return BadRequest(new { message = "uma tarefa feita não fica aberta." });

        var entries = LogFilters.Apply(_store.List(), new LogQuery(Day: day, Text: q, Kind: parsedKind, OpenOnly: open));
        return Ok(entries);
    }

    [HttpGet("{id:int}")]
    public ActionResult<LogEntry> GetById(int id)
    {
        var entry = _store.List().FirstOrDefault(item => item.Id == id);
        if (entry is null)
            return NotFound(new { message = $"não achei a entrada {id}." });

        return Ok(entry);
    }

    [HttpGet("/api/log")]
    public ActionResult GetLog([FromQuery] int? days, [FromQuery] DateOnly? day, [FromQuery] string? q, [FromQuery] bool today = false)
    {
        if (days is <= 0)
            return BadRequest(new { message = "days precisa ser maior que zero." });

        if (days is not null && day is not null)
            return BadRequest(new { message = "usa day ou days." });

        var all = _store.List();
        if (all.Count == 0)
            return Content(LogFormatter.EmptyStore(), "text/plain; charset=utf-8");

        var query = new LogQuery(days, day, q, today);
        string body;
        if (today && day is null && days is null)
        {
            var source = LogFilters.Apply(all, new LogQuery(Text: q));
            body = LogFormatter.FormatToday(source);
        }
        else
        {
            var shown = LogFilters.Apply(all, query);
            body = LogFormatter.FormatHistory(shown);
            if (shown.Count > 0 && Scope(query) is string scope)
                body = scope + "\n" + body;
        }

        return Content(LogFormatter.WithOpenFooter(body, LogFilters.OpenCount(all)), "text/plain; charset=utf-8");
    }

    [HttpPost]
    public ActionResult<LogEntry> Create([FromBody] CreateEntryRequest request)
    {
        try
        {
            var entry = _store.Add(request.Kind, request.Message);
            return CreatedAtAction(nameof(GetById), new { id = entry.Id }, entry);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpPut("{id:int}")]
    public ActionResult<LogEntry> Update(int id, [FromBody] UpdateEntryRequest request)
    {
        try
        {
            return _store.Edit(id, request.Message) switch
            {
                EditResult.Success success => Ok(success.Entry),
                EditResult.NotFound => NotFound(new { message = $"não achei a entrada {id}." }),
                _ => BadRequest(new { message = "não consegui editar a entrada." })
            };
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpPost("{id:int}/done")]
    public async Task<ActionResult<LogEntry>> Close(int id)
    {
        CloseEntryRequest? request = null;
        if (Request.ContentLength is > 0)
        {
            try
            {
                request = await Request.ReadFromJsonAsync<CloseEntryRequest>();
            }
            catch (JsonException)
            {
                return BadRequest(new { message = "o corpo precisa ser JSON." });
            }
        }

        try
        {
            return _store.Close(id, request?.Note) switch
            {
                CloseResult.Success success => Ok(success.Entry),
                CloseResult.NotFound => NotFound(new { message = $"não achei a entrada {id}." }),
                CloseResult.NotADemand => Conflict(new { message = $"a entrada {id} já é uma tarefa feita." }),
                CloseResult.AlreadyClosed => Conflict(new { message = $"a demanda {id} já está fechada." }),
                _ => BadRequest(new { message = "não consegui fechar a demanda." })
            };
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpDelete("last")]
    public ActionResult<LogEntry> Undo()
    {
        var removed = _store.RemoveLast();
        if (removed is null)
            return NotFound(new { message = "não há registro para desfazer." });

        return Ok(removed);
    }

    private static bool TryParseKind(string? kind, out EntryKind? parsed, out string? error)
    {
        parsed = null;
        error = null;
        if (string.IsNullOrWhiteSpace(kind))
            return true;

        if (!EntryKinds.TryParse(kind, out var value))
        {
            error = "kind precisa ser feita ou demanda.";
            return false;
        }

        parsed = value;
        return true;
    }

    private static string? Scope(LogQuery query)
    {
        if (query.Day is DateOnly day)
            return $"dia {day:yyyy-MM-dd}";

        if (query.Days is int days)
            return days == 1 ? "último dia" : $"últimos {days} dias";

        return null;
    }
}

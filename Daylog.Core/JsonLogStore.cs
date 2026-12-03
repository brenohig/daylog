using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Daylog.Core;

public sealed class JsonLogStore : ILogStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _path;

    public JsonLogStore(string path)
    {
        _path = path;
    }

    public IReadOnlyList<LogEntry> List() => WithLock(() => Load().Entries.ToList());

    public LogEntry Add(EntryKind kind, string message)
    {
        var text = LogText.Normalize(message);

        return WithLock(() =>
        {
            var file = Load();
            var nextId = file.Entries.Count == 0 ? 1 : file.Entries.Max(entry => entry.Id) + 1;
            if (file.NextId > nextId)
                nextId = file.NextId;

            var entry = new LogEntry
            {
                Id = nextId,
                Kind = kind,
                Message = text,
                CreatedAt = DateTimeOffset.Now
            };

            file.Entries.Add(entry);
            file.NextId = nextId + 1;
            Save(file);
            return entry;
        });
    }

    public CloseResult Close(int id, string? note)
    {
        var closeNote = LogText.NormalizeOptional(note);

        return WithLock(() =>
        {
            var file = Load();
            var entry = file.Entries.FirstOrDefault(item => item.Id == id);
            if (entry is null)
                return (CloseResult)new CloseResult.NotFound(id);

            if (entry.Kind != EntryKind.Demand)
                return new CloseResult.NotADemand(entry);

            if (entry.ClosedAt is not null)
                return new CloseResult.AlreadyClosed(entry);

            entry.ClosedAt = DateTimeOffset.Now;
            entry.CloseNote = closeNote;
            Save(file);
            return new CloseResult.Success(entry);
        });
    }

    public EditResult Edit(int id, string message)
    {
        var text = LogText.Normalize(message);

        return WithLock(() =>
        {
            var file = Load();
            var entry = file.Entries.FirstOrDefault(item => item.Id == id);
            if (entry is null)
                return (EditResult)new EditResult.NotFound(id);

            entry.Message = text;
            Save(file);
            return new EditResult.Success(entry);
        });
    }

    public LogEntry? RemoveLast() => WithLock(() =>
    {
        var file = Load();
        var last = file.Entries.OrderByDescending(entry => entry.Id).FirstOrDefault();
        if (last is null)
            return null;

        file.Entries.Remove(last);
        Save(file);
        return last;
    });

    private T WithLock<T>(Func<T> action)
    {
        using var _ = AcquireLock();
        return action();
    }

    private FileStream AcquireLock()
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(_path))!;
        Directory.CreateDirectory(directory);
        var lockPath = _path + ".lock";
        var deadline = DateTime.UtcNow.AddSeconds(5);

        while (true)
        {
            try
            {
                return new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (DateTime.UtcNow < deadline)
            {
                Thread.Sleep(50);
            }
            catch (IOException)
            {
                throw new IOException("outro daylog está gravando. tenta de novo daqui a pouco.");
            }
        }
    }

    private LogFile Load()
    {
        if (!File.Exists(_path))
            return new LogFile();

        try
        {
            var json = File.ReadAllText(_path);
            if (string.IsNullOrWhiteSpace(json))
                return new LogFile();

            return JsonSerializer.Deserialize<LogFile>(json, JsonOptions) ?? new LogFile();
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"não consegui ler {_path}.", exception);
        }
    }

    private void Save(LogFile file)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(_path))!;
        Directory.CreateDirectory(directory);
        var json = JsonSerializer.Serialize(file, JsonOptions);
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, json + Environment.NewLine);
        File.Move(temporary, _path, overwrite: true);
    }

    private sealed class LogFile
    {
        public int NextId { get; set; } = 1;
        public List<LogEntry> Entries { get; set; } = [];
    }
}

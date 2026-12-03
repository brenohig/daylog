using System.Text.Json;
using System.Text.Json.Serialization;

namespace Daylog.Core;

[JsonConverter(typeof(EntryKindJsonConverter))]
public enum EntryKind
{
    Done,
    Demand
}

public static class EntryKinds
{
    public static bool TryParse(string? value, out EntryKind kind)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "done":
            case "feita":
            case "feito":
                kind = EntryKind.Done;
                return true;
            case "demand":
            case "demanda":
                kind = EntryKind.Demand;
                return true;
            default:
                kind = default;
                return false;
        }
    }

    public static string Label(EntryKind kind) => kind switch
    {
        EntryKind.Demand => "demanda",
        _ => "feita"
    };
}

public sealed class EntryKindJsonConverter : JsonConverter<EntryKind>
{
    public override EntryKind Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                if (EntryKinds.TryParse(reader.GetString(), out var kind))
                    return kind;
                break;
            case JsonTokenType.Number:
                if (reader.TryGetInt32(out var number) && Enum.IsDefined((EntryKind)number))
                    return (EntryKind)number;
                break;
        }

        throw new JsonException("kind precisa ser feita ou demanda.");
    }

    public override void Write(Utf8JsonWriter writer, EntryKind value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(EntryKinds.Label(value));
    }
}

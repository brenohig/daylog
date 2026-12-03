namespace Daylog.Core;

public static class LogText
{
    public const int MaxLength = 500;

    public static string Normalize(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("falta a mensagem.");

        var text = Collapse(message);
        if (text.Length > MaxLength)
            throw new ArgumentException($"a mensagem passa de {MaxLength} caracteres.");

        return text;
    }

    public static string? NormalizeOptional(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return null;

        return Normalize(message);
    }

    private static string Collapse(string message)
    {
        var parts = message.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(' ', parts);
    }
}

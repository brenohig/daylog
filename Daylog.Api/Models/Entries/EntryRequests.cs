using System.ComponentModel.DataAnnotations;
using Daylog.Core;

namespace Daylog.Api.Models.Entries;

public class CreateEntryRequest
{
    [Required]
    [MaxLength(LogText.MaxLength)]
    public string Message { get; set; } = string.Empty;

    public EntryKind Kind { get; set; } = EntryKind.Done;
}

public class UpdateEntryRequest
{
    [Required]
    [MaxLength(LogText.MaxLength)]
    public string Message { get; set; } = string.Empty;
}

public class CloseEntryRequest
{
    [MaxLength(LogText.MaxLength)]
    public string? Note { get; set; }
}

using System.ComponentModel.DataAnnotations;
using Kiikiiworld.Api.Models;

namespace Kiikiiworld.Api.Dtos;

public class HabitDto
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public HabitType Type { get; set; }
    public bool MemosEnabled { get; set; }
    public int SortOrder { get; set; }
    public bool Archived { get; set; }
    public required List<HabitEntryDto> Entries { get; set; }
}

public class HabitEntryDto
{
    public DateOnly Date { get; set; }
    public int? Minutes { get; set; }
    public bool Done { get; set; }
    public string? Memo { get; set; }
}

public class SaveHabitDto
{
    [Required]
    [MaxLength(100)]
    public required string Name { get; set; }

    [EnumDataType(typeof(HabitType))]
    public HabitType Type { get; set; }

    public bool MemosEnabled { get; set; }
    public bool Archived { get; set; }
    public int? SortOrder { get; set; }
}

// The full desired state of one day's entry; it replaces whatever was there.
public class SaveHabitEntryDto
{
    public int? Minutes { get; set; }
    public bool Done { get; set; }

    [MaxLength(1000)]
    public string? Memo { get; set; }
}

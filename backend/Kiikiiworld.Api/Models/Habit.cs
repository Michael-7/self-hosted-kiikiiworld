namespace Kiikiiworld.Api.Models;

public class Habit
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public HabitType Type { get; set; }
    public bool MemosEnabled { get; set; }
    public int SortOrder { get; set; }
    public bool Archived { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<HabitEntry> Entries { get; set; } = [];
}

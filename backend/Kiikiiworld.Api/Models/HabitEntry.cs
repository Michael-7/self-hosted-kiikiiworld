namespace Kiikiiworld.Api.Models;

// One row per habit per day.
public class HabitEntry
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }

    // Minutes habits: 5, 10, 20, 30, or 45 meaning "more than 30".
    public int? Minutes { get; set; }

    // Check habits.
    public bool Done { get; set; }

    public string? Memo { get; set; }

    public int HabitId { get; set; }
    public Habit? Habit { get; set; }
}

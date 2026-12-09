using Kiikiiworld.Api.Data;
using Kiikiiworld.Api.Dtos;
using Kiikiiworld.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Kiikiiworld.Api.Endpoints;

// Admin-only habit tracker. Dates always come from the client so "today" is the device's local day.
public static class HabitEndpoints
{
    private static readonly int[] AllowedMinutes = [5, 10, 20, 30, 45];

    public static void MapHabitEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/habits").RequireAuthorization();

        group.MapGet("/", async (DateOnly? from, bool? includeArchived, KiikiiContext db) =>
        {
            var since = from ?? DateOnly.FromDateTime(DateTime.Today.AddDays(-7 * 24));
            var withArchived = includeArchived ?? false;

            var habits = await db.Habits
                .AsNoTracking()
                .Where(h => withArchived || !h.Archived)
                .OrderBy(h => h.SortOrder).ThenBy(h => h.Id)
                .Select(h => new HabitDto
                {
                    Id = h.Id,
                    Name = h.Name,
                    Type = h.Type,
                    MemosEnabled = h.MemosEnabled,
                    SortOrder = h.SortOrder,
                    Archived = h.Archived,
                    Entries = h.Entries
                        .Where(e => e.Date >= since)
                        .OrderBy(e => e.Date)
                        .Select(e => new HabitEntryDto { Date = e.Date, Minutes = e.Minutes, Done = e.Done, Memo = e.Memo })
                        .ToList(),
                })
                .ToListAsync();

            return Results.Ok(habits);
        });

        group.MapPost("/", async (SaveHabitDto dto, KiikiiContext db) =>
        {
            var name = dto.Name.Trim();
            if (name.Length == 0) return NameRequired();

            var nextOrder = (await db.Habits.MaxAsync(h => (int?)h.SortOrder) ?? -1) + 1;
            var habit = new Habit
            {
                Name = name,
                Type = dto.Type,
                MemosEnabled = dto.MemosEnabled,
                Archived = dto.Archived,
                SortOrder = dto.SortOrder ?? nextOrder,
                CreatedAt = DateTime.UtcNow,
            };

            db.Habits.Add(habit);
            await db.SaveChangesAsync();

            return Results.Created($"/habits/{habit.Id}", ToDto(habit));
        });

        group.MapPut("/{id:int}", async (int id, SaveHabitDto dto, KiikiiContext db) =>
        {
            var habit = await db.Habits.FindAsync(id);
            if (habit is null) return Results.NotFound();

            var name = dto.Name.Trim();
            if (name.Length == 0) return NameRequired();

            habit.Name = name;
            habit.Type = dto.Type;
            habit.MemosEnabled = dto.MemosEnabled; // turning memos off only hides them; stored memos are kept
            habit.Archived = dto.Archived;
            if (dto.SortOrder is { } order) habit.SortOrder = order;

            await db.SaveChangesAsync();
            return Results.Ok(ToDto(habit));
        });

        group.MapPut("/{id:int}/entries/{date}", async (int id, DateOnly date, SaveHabitEntryDto dto, KiikiiContext db) =>
        {
            if (!await db.Habits.AnyAsync(h => h.Id == id)) return Results.NotFound();

            if (dto.Minutes is { } minutes && !AllowedMinutes.Contains(minutes))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["minutes"] = ["Minutes must be 5, 10, 20, 30 or 45."] });
            }

            var memo = string.IsNullOrWhiteSpace(dto.Memo) ? null : dto.Memo.Trim();
            var entry = await db.HabitEntries.FirstOrDefaultAsync(e => e.HabitId == id && e.Date == date);

            // An entry with nothing in it is the same as no entry.
            if (dto.Minutes is null && !dto.Done && memo is null)
            {
                if (entry is not null)
                {
                    db.HabitEntries.Remove(entry);
                    await db.SaveChangesAsync();
                }
                return Results.NoContent();
            }

            if (entry is null)
            {
                entry = new HabitEntry { HabitId = id, Date = date };
                db.HabitEntries.Add(entry);
            }

            entry.Minutes = dto.Minutes;
            entry.Done = dto.Done;
            entry.Memo = memo;

            await db.SaveChangesAsync();
            return Results.Ok(new HabitEntryDto { Date = entry.Date, Minutes = entry.Minutes, Done = entry.Done, Memo = entry.Memo });
        });
    }

    private static IResult NameRequired() =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = ["Name is required."] });

    private static HabitDto ToDto(Habit h) => new()
    {
        Id = h.Id,
        Name = h.Name,
        Type = h.Type,
        MemosEnabled = h.MemosEnabled,
        SortOrder = h.SortOrder,
        Archived = h.Archived,
        Entries = [],
    };
}

using Kiikiiworld.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Kiikiiworld.Api.Data;

public class KiikiiContext(DbContextOptions<KiikiiContext> options) : DbContext(options)
{
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<PostType> PostTypes => Set<PostType>();
    public DbSet<Media> Media => Set<Media>();
    public DbSet<Habit> Habits => Set<Habit>();
    public DbSet<HabitEntry> HabitEntries => Set<HabitEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Media>()
            .Property(m => m.Type)
            .HasConversion<string>();

        modelBuilder.Entity<Habit>(habit =>
        {
            habit.Property(h => h.Name).HasMaxLength(100);
            habit.Property(h => h.Type).HasConversion<string>();
            habit.HasMany(h => h.Entries)
                .WithOne(e => e.Habit)
                .HasForeignKey(e => e.HabitId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<HabitEntry>(entry =>
        {
            entry.HasIndex(e => new { e.HabitId, e.Date }).IsUnique();
            entry.Property(e => e.Memo).HasMaxLength(1000);
        });
    }
}

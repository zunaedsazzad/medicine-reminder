using MedicineReminder.Models;
using Microsoft.EntityFrameworkCore;

namespace MedicineReminder.Data;

/// <summary>
/// The EF Core database session. Each <see cref="DbSet{TEntity}"/> becomes a
/// table, and querying one with LINQ is translated into SQL against the
/// SQLite file on the device.
/// </summary>
public class AppDbContext : DbContext
{
	public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
	{
	}

	public DbSet<Medicine> Medicines => Set<Medicine>();
	public DbSet<DoseSchedule> DoseSchedules => Set<DoseSchedule>();
	public DbSet<DoseLog> DoseLogs => Set<DoseLog>();

	/// <summary>
	/// Rules EF Core cannot infer from the classes alone: delete behaviour,
	/// indexes, and uniqueness constraints.
	/// </summary>
	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<Medicine>(entity =>
		{
			entity.HasIndex(m => m.IsArchived);

			// Deleting a medicine deletes its schedules, and (via the rule
			// below) their logs. Cascade is right here: a schedule has no
			// meaning without the medicine it belongs to.
			entity.HasMany(m => m.Schedules)
				  .WithOne(s => s.Medicine)
				  .HasForeignKey(s => s.MedicineId)
				  .OnDelete(DeleteBehavior.Cascade);
		});

		modelBuilder.Entity<DoseSchedule>(entity =>
		{
			// The home screen loads "every schedule for today" constantly, so
			// this index keeps that query fast as history grows.
			entity.HasIndex(s => new { s.MedicineId, s.TimeOfDay });

			entity.HasMany(s => s.Logs)
				  .WithOne(l => l.DoseSchedule)
				  .HasForeignKey(l => l.DoseScheduleId)
				  .OnDelete(DeleteBehavior.Cascade);
		});

		modelBuilder.Entity<DoseLog>(entity =>
		{
			// One log per dose per day. Without this, double-tapping নিয়েছি
			// could write two rows and the day's count would be wrong.
			entity.HasIndex(l => new { l.DoseScheduleId, l.Date }).IsUnique();
		});
	}
}

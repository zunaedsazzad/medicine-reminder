using Microsoft.EntityFrameworkCore;

namespace MedicineReminder.Data;

/// <summary>
/// Decides where the SQLite file lives and makes sure the tables exist.
/// </summary>
public static class DatabaseBootstrapper
{
	public const string DatabaseFileName = "medicinereminder.db3";

	/// <summary>
	/// Full path to the database file. <c>FileSystem.AppDataDirectory</c> is the
	/// app's private storage — on Android nothing else on the device can read
	/// it, and it survives app updates while being removed on uninstall.
	/// </summary>
	public static string DatabasePath =>
		Path.Combine(FileSystem.AppDataDirectory, DatabaseFileName);

	/// <summary>
	/// Creates the database file and tables on first launch.
	/// </summary>
	/// <remarks>
	/// <c>EnsureCreated</c> creates the schema from the current models but has
	/// no concept of upgrades — if you add a property later it will not alter
	/// the existing table. That is fine while the shape is still changing (just
	/// uninstall and reinstall). Before the first real user has data worth
	/// keeping, switch this to EF Core migrations and call
	/// <c>db.Database.Migrate()</c> instead.
	/// </remarks>
	public static async Task InitializeAsync(IDbContextFactory<AppDbContext> factory)
	{
		await using var db = await factory.CreateDbContextAsync();
		await db.Database.EnsureCreatedAsync();
	}
}

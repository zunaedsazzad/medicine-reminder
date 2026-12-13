namespace MedicineReminder.Models;

/// <summary>
/// What happened to a scheduled dose on one particular day.
/// </summary>
/// <remarks>
/// There is deliberately no "Pending" value. A dose is pending when no
/// <see cref="DoseLog"/> row exists for it yet, and "missed" is only written
/// once its time has passed with no log. Storing Pending would mean creating a
/// row for every medicine every day just to say "nothing happened yet".
/// </remarks>
public enum DoseStatus
{
	/// <summary>নিয়েছি — the user confirmed they took it.</summary>
	Taken = 0,

	/// <summary>The user deliberately skipped this dose.</summary>
	Skipped = 1,

	/// <summary>মিস হয়েছে — the time passed without a response.</summary>
	Missed = 2
}

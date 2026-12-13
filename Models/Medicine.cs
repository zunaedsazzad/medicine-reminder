using System.ComponentModel.DataAnnotations;

namespace MedicineReminder.Models;

/// <summary>
/// A drug the user is taking. This describes the medicine itself only — when to
/// take it lives in <see cref="DoseSchedule"/>, and whether a given dose was
/// actually taken lives in <see cref="DoseLog"/>.
/// </summary>
public class Medicine
{
	/// <summary>
	/// Primary key. EF Core treats a property named Id (or MedicineId) as the
	/// key automatically, and SQLite fills it in on insert.
	/// </summary>
	public int Id { get; set; }

	/// <summary>Display name, e.g. "ওমিপ্রাজল ২০". Read aloud by the speak button.</summary>
	[MaxLength(120)]
	public string Name { get; set; } = string.Empty;

	/// <summary>
	/// Free-text dose instruction shown under the name, e.g.
	/// "১টি ট্যাবলেট, খাবারের পরে". Kept as text because the UI only ever displays it.
	/// </summary>
	[MaxLength(200)]
	public string? DoseText { get; set; }

	/// <summary>First day this medicine should appear on the home screen.</summary>
	public DateOnly StartDate { get; set; }

	/// <summary>Last day it applies. <c>null</c> means ongoing with no end date.</summary>
	public DateOnly? EndDate { get; set; }

	/// <summary>
	/// Hidden from the home screen without deleting it, so past
	/// <see cref="DoseLog"/> history stays intact.
	/// </summary>
	public bool IsArchived { get; set; }

	public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;

	/// <summary>
	/// The times of day this medicine is taken. A medicine taken morning and
	/// night has two schedules — that is how মেটফরমিন appears twice on the home
	/// screen while remaining one medicine here.
	/// </summary>
	public List<DoseSchedule> Schedules { get; set; } = new();

	/// <summary>True when this medicine applies on the given day.</summary>
	public bool IsActiveOn(DateOnly date) =>
		!IsArchived && date >= StartDate && (EndDate is null || date <= EndDate);
}

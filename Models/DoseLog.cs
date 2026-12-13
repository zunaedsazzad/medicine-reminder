namespace MedicineReminder.Models;

/// <summary>
/// The record of a single dose on a single day — "মেটফরমিন ৫০০, ৯:০০ রাত,
/// 29 September, taken". One row per schedule per day, written only once the
/// dose is resolved; no row means the dose is still pending.
/// </summary>
public class DoseLog
{
	public int Id { get; set; }

	/// <summary>Foreign key to the schedule this log resolves.</summary>
	public int DoseScheduleId { get; set; }

	public DoseSchedule DoseSchedule { get; set; } = null!;

	/// <summary>
	/// The calendar day this log is for — the date the dose was *scheduled*,
	/// which is not always the date it was recorded (a 11pm dose confirmed at
	/// 12:10am belongs to the previous day).
	/// </summary>
	public DateOnly Date { get; set; }

	public DoseStatus Status { get; set; }

	/// <summary>
	/// The moment the user tapped নিয়েছি, or the moment the app swept the dose
	/// into <see cref="DoseStatus.Missed"/>. Useful later for "you usually take
	/// this 40 minutes late" style insights.
	/// </summary>
	public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.Now;
}

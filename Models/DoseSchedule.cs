namespace MedicineReminder.Models;

/// <summary>
/// One recurring time of day at which a <see cref="Medicine"/> should be taken,
/// e.g. "মেটফরমিন ৫০০ at 08:30, সকাল". Repeats every day the parent medicine is active.
/// </summary>
public class DoseSchedule
{
	public int Id { get; set; }

	/// <summary>
	/// Foreign key to the owning medicine. EF Core pairs this with the
	/// <see cref="Medicine"/> navigation property below to build the relationship.
	/// </summary>
	public int MedicineId { get; set; }

	/// <summary>
	/// Navigation property back to the parent. <c>null!</c> tells the compiler
	/// "EF will populate this" so nullable warnings stay quiet — it is only null
	/// on an object you have just constructed yourself.
	/// </summary>
	public Medicine Medicine { get; set; } = null!;

	/// <summary>
	/// Clock time of the dose, e.g. 08:30. <see cref="TimeOnly"/> is a time with
	/// no date attached, which is exactly what a repeating schedule needs.
	/// </summary>
	public TimeOnly TimeOfDay { get; set; }

	/// <summary>
	/// Which section of the home screen this dose is listed under. Stored rather
	/// than derived from <see cref="TimeOfDay"/> so the user stays in control —
	/// use <see cref="SuggestShift"/> to pre-fill it in the add-medicine form.
	/// </summary>
	public Shift Shift { get; set; }

	/// <summary>Whether a reminder notification should fire for this dose.</summary>
	public bool IsReminderEnabled { get; set; } = true;

	/// <summary>The per-day record of what happened to this dose.</summary>
	public List<DoseLog> Logs { get; set; } = new();

	/// <summary>
	/// Best-guess shift for a time of day, using the ranges shown in the UI.
	/// Anything before noon is সকাল, anything from 17:00 is রাত, else দুপুর.
	/// </summary>
	public static Shift SuggestShift(TimeOnly time) => time.Hour switch
	{
		< 12 => Shift.Morning,
		< 17 => Shift.Noon,
		_ => Shift.Night
	};
}

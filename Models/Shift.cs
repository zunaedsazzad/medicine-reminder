namespace MedicineReminder.Models;

/// <summary>
/// The three parts of the day the home screen groups medicines under.
/// Matches the SHIFTS object in the HTML prototype.
/// </summary>
public enum Shift
{
	/// <summary>সকাল — roughly 6:00–11:00.</summary>
	Morning = 0,

	/// <summary>দুপুর — roughly 12:00–16:00.</summary>
	Noon = 1,

	/// <summary>রাত — roughly 19:00–23:00.</summary>
	Night = 2
}

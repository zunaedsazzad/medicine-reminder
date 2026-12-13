namespace MedicineReminder;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	// .NET 9+ replaces the old `MainPage = new AppShell()` with CreateWindow.
	// MAUI calls this to build the app's root window.
	protected override Window CreateWindow(IActivationState? activationState)
		=> new Window(new AppShell());
}

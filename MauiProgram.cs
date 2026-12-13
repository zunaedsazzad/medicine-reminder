using MedicineReminder.Data;
using MedicineReminder.Views;
using Microsoft.EntityFrameworkCore;

namespace MedicineReminder;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// A *factory* rather than AddDbContext: a DbContext is not thread-safe
		// and is meant to be short-lived, but a mobile app has no per-request
		// scope to hang one on. So each piece of work creates its own context,
		// uses it, and disposes it.
		builder.Services.AddDbContextFactory<AppDbContext>(options =>
			options.UseSqlite($"Data Source={DatabaseBootstrapper.DatabasePath}"));

		builder.Services.AddTransient<MainPage>();

		var app = builder.Build();

		// Create the tables before any page can query them.
		var factory = app.Services.GetRequiredService<IDbContextFactory<AppDbContext>>();
		DatabaseBootstrapper.InitializeAsync(factory).GetAwaiter().GetResult();

		return app;
	}
}

using Microsoft.Extensions.Logging;

namespace Distribuidora.Mobile;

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

		builder.Services.AddSingleton<Services.ApiSession>();
		builder.Services.AddSingleton<Services.LocalCatalogRepository>();
		builder.Services.AddSingleton<Services.DraftOrderRepository>();
		builder.Services.AddSingleton<HttpClient>();
		builder.Services.AddSingleton<Services.ApiAuthService>();
		builder.Services.AddSingleton<Services.CatalogSyncService>();
		builder.Services.AddSingleton<Services.SalesApiService>();
		builder.Services.AddSingleton<Services.DraftCycleService>();
		builder.Services.AddSingleton<MainPage>();
		builder.Services.AddSingleton<LoginPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}

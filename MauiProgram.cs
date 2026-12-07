using Microsoft.Extensions.Logging;
using AutoLog.Services;
using AutoLog.ViewModels;
using AutoLog.Views;

namespace AutoLog;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		#if IOS
SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_sqlite3());
SQLitePCL.raw.FreezeProvider(true);
#else
SQLitePCL.Batteries_V2.Init();
#endif
		var builder = MauiApp.CreateBuilder();
		#if IOS
Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping(nameof(Microsoft.Maui.IEntry.IsPassword), (handler, view) =>
{
    if (view.IsPassword)
    {
        handler.PlatformView.TextContentType = UIKit.UITextContentType.OneTimeCode;
    }
});
#endif
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

     // Реєструємо нашу базу даних як Singleton (один екземпляр на весь додаток)
        builder.Services.AddSingleton<LocalDatabase>();
		builder.Services.AddSingleton<OptimizationService>();

    // Реєструємо ViewModel та View
        builder.Services.AddTransient<VehiclesViewModel>();
        builder.Services.AddTransient<VehiclesPage>();

		builder.Services.AddTransient<AddVehicleViewModel>();
        builder.Services.AddTransient<AddVehiclePage>();

		builder.Services.AddTransient<FuelHistoryViewModel>();
        builder.Services.AddTransient<FuelHistoryPage>();

		builder.Services.AddTransient<AddFuelRecordViewModel>();
        builder.Services.AddTransient<AddFuelRecordPage>();

		builder.Services.AddTransient<OptimizerViewModel>();
        builder.Services.AddTransient<OptimizerPage>();

		builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<SettingsPage>();

		builder.Services.AddTransient<AuthViewModel>();
        builder.Services.AddTransient<AuthPage>(); 

		builder.Services.AddSingleton<RecommendationService>();

		builder.Services.AddSingleton<CarCatalogService>();

		builder.Services.AddSingleton<FuelMarketService>();
		builder.Services.AddSingleton<GeoStationService>();

		builder.Services.AddTransient<AnalyticsViewModel>();
        builder.Services.AddTransient<AnalyticsPage>();

		return builder.Build();
	}
}

using Microsoft.Extensions.Logging;
using AlarmTray.MAUI.Services;
using AlarmTray.MAUI.Platforms.Android.Services;

namespace AlarmTray.MAUI;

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

#if DEBUG
		builder.Logging.AddDebug();
#endif

		builder.Services.AddSingleton<MainPage>();

#if ANDROID
		builder.Services.AddSingleton<IAlarmService, AndroidAlarmService>();

#endif

		return builder.Build();
	}
}

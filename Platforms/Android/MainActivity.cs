using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.App;
using AndroidX.Core.Content;

namespace AlarmTray.MAUI;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, Exported = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
	private const int NotificationPermissionRequestCode = 1001;

	protected override void OnCreate(Bundle savedInstanceState)
	{
		base.OnCreate(savedInstanceState);
		RequestNotificationPermissionIfNeeded();

		// Les touches de volume règlent le flux alarme (réglage du volume mémorisé pendant le test)
		VolumeControlStream = global::Android.Media.Stream.Alarm;
	}

	// Android 13+ : POST_NOTIFICATIONS doit être demandée à l'exécution
	private void RequestNotificationPermissionIfNeeded()
	{
		if (!OperatingSystem.IsAndroidVersionAtLeast(33)) return;

		if (ContextCompat.CheckSelfPermission(this, global::Android.Manifest.Permission.PostNotifications) != Permission.Granted)
		{
			ActivityCompat.RequestPermissions(this, new[] { global::Android.Manifest.Permission.PostNotifications }, NotificationPermissionRequestCode);
		}
	}
}

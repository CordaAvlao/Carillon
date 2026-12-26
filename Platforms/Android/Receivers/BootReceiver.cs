using Android.App;
using Android.Content;
using AlarmTray.MAUI.Services;
using AlarmTray.MAUI.Platforms.Android.Services;
using System.Linq;

namespace AlarmTray.MAUI.Platforms.Android.Receivers
{
    [BroadcastReceiver(Enabled = true, Exported = false)]
    [IntentFilter(new[] { Intent.ActionBootCompleted })]
    public class BootReceiver : BroadcastReceiver
    {
        public override void OnReceive(Context context, Intent intent)
        {
            if (intent?.Action != Intent.ActionBootCompleted) return;

            // GoAsync : garde le processus en vie jusqu'à la fin du travail asynchrone
            var pending = GoAsync();
            Task.Run(async () =>
            {
                try
                {
                    VolumeGuard.Restore(context); // volume du téléphone resté modifié si l'app a planté pendant une sonnerie
                    var alarms = await AlarmStorageService.LoadAlarmsAsync();
                    // Receiver créé par Android, hors conteneur MAUI : instanciation directe
                    IAlarmService alarmService = new AndroidAlarmService();
                    foreach (var alarm in alarms.Where(a => a.IsEnabled))
                    {
                        alarmService.ScheduleAlarm(alarm);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"BootReceiver: {ex.Message}");
                }
                finally
                {
                    pending?.Finish();
                }
            });
        }
    }
}

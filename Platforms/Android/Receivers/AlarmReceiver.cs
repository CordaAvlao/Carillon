using Android.App;
using Android.Content;
using AlarmTray.MAUI.Models;
using AlarmTray.MAUI.Platforms.Android.Services;
using System.Linq;

namespace AlarmTray.MAUI.Platforms.Android.Receivers
{

    [BroadcastReceiver(Enabled = true, Exported = false)]
    public class AlarmReceiver : BroadcastReceiver
    {
        public override void OnReceive(Context context, Intent intent)
        {
            if (context == null || intent == null) return;

            // Le déclenchement a été programmé par AlarmSchedule sur un jour/créneau valide :
            // on lance le service de sonnerie, puis on reprogramme le suivant depuis l'horaire théorique.
            var ring = new Intent(context, typeof(AlarmRingService));
            ring.PutExtra("SoundType", intent.GetStringExtra("SoundType") ?? "StandardBeep");
            ring.PutExtra("Volume", intent.GetFloatExtra("Volume", 1.0f));
            ring.PutExtra("Id", intent.GetIntExtra("Id", 1));
            ring.PutExtra("CustomSound", intent.GetStringExtra("CustomSound"));
            ring.PutExtra("IsHourly", intent.GetBooleanExtra("IsHourly", false)); // carillon : son bref, sans boucle

            if (OperatingSystem.IsAndroidVersionAtLeast(26))
                context.StartForegroundService(ring);

            else
                context.StartService(ring);

            RescheduleNext(context, intent);
        }

        // Reconstruit le modèle depuis les extras de l'intent (jours, mode horaire, heures)
        private static AlarmModel BuildModel(Intent intent)
        {
            var model = new AlarmModel { IsHourlyMode = intent.GetBooleanExtra("IsHourly", false) };

            if (TimeSpan.TryParse(intent.GetStringExtra("Time"), out var t)) model.Time = t;
            if (TimeSpan.TryParse(intent.GetStringExtra("StartTime"), out var s)) model.StartTime = s;
            if (TimeSpan.TryParse(intent.GetStringExtra("EndTime"), out var e)) model.EndTime = e;

            var daysStr = intent.GetStringExtra("Days");

            if (!string.IsNullOrEmpty(daysStr))
            {
                model.Days = daysStr.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                    .Select(d => (DayOfWeek)int.Parse(d)).ToList();
            }
            return model;
        }

        private static void RescheduleNext(Context context, Intent intent)
        {
            var next = AlarmSchedule.Next(BuildModel(intent), DateTime.Now);
            if (next == null) return; // plus aucun jour actif

            var alarmManager = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
            var pendingIntent = PendingIntent.GetBroadcast(context, intent.GetIntExtra("Id", 0), intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);


            long triggerTime = (long)(next.Value.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;

            if (OperatingSystem.IsAndroidVersionAtLeast(23))
                alarmManager.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerTime, pendingIntent);
            else
                alarmManager.SetExact(AlarmType.RtcWakeup, triggerTime, pendingIntent);
        }
    }
}

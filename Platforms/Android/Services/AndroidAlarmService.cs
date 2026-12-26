using Android.App;
using Android.Content;
using Android.OS;
using AlarmTray.MAUI.Platforms.Android.Receivers;
using AlarmTray.MAUI.Services;
using AlarmTray.MAUI.Helpers;
using AlarmTray.MAUI.Models;
using System.Linq;


namespace AlarmTray.MAUI.Platforms.Android.Services
{
    public class AndroidAlarmService : IAlarmService

    {
        // Ancienne API (alarme simple sans modèle) : déclenchement unique à l'heure donnée
        public void ScheduleAlarm(DateTime time, SoundType soundType)
        {
            ScheduleAlarmInternal(time, soundType, 1.0f, 0, null);
        }

        public void ScheduleAlarm(AlarmModel alarm)
        {
            // Calcul unique (jours + mode horaire) partagé avec le receiver
            var next = AlarmSchedule.Next(alarm, DateTime.Now);
            if (next == null)
            {
                // Aucun jour actif : rien à programmer, on annule l'éventuel déclenchement existant
                CancelAlarm(alarm);
                return;

            }

            ScheduleAlarmInternal(next.Value, alarm.Sound, (float)alarm.Volume, alarm.GetHashCodeId(), alarm);
        }

        private void ScheduleAlarmInternal(DateTime time, SoundType soundType, float volume, int requestCode, AlarmModel alarm)
        {
            var intent = new Intent(Platform.AppContext, typeof(AlarmReceiver));
            intent.PutExtra("SoundType", soundType.ToString());
            intent.PutExtra("Volume", volume);
            intent.PutExtra("Id", requestCode);

            if (alarm != null)
            {
                // Le receiver reconstruit le modèle depuis ces extras pour calculer le prochain déclenchement
                intent.PutExtra("IsHourly", alarm.IsHourlyMode);
                intent.PutExtra("CustomSound", alarm.ActiveCustomSound);

                intent.PutExtra("Time", alarm.Time.ToString());
                intent.PutExtra("StartTime", alarm.StartTime.ToString());
                intent.PutExtra("EndTime", alarm.EndTime.ToString());
                intent.PutExtra("Days", string.Join(",", alarm.Days.Select(d => (int)d)));
            }

            var pendingIntent = PendingIntent.GetBroadcast(Platform.AppContext, requestCode, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
            var alarmManager = (AlarmManager)Platform.AppContext.GetSystemService(Context.AlarmService);

            long triggerTime = (long)(time.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;

            if (OperatingSystem.IsAndroidVersionAtLeast(31) && !alarmManager.CanScheduleExactAlarms())
            {
                var intentSettings = new Intent(global::Android.Provider.Settings.ActionRequestScheduleExactAlarm);
                intentSettings.SetFlags(ActivityFlags.NewTask);
                Platform.AppContext.StartActivity(intentSettings);

                return;
            }

            try
            {
                if (OperatingSystem.IsAndroidVersionAtLeast(23))
                {
                    alarmManager.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerTime, pendingIntent);
                }
                else
                {
                    alarmManager.SetExact(AlarmType.RtcWakeup, triggerTime, pendingIntent);

                }
            }
            catch (Exception)
            {
                try
                {
                    alarmManager.Set(AlarmType.RtcWakeup, triggerTime, pendingIntent);
                }
                catch (Exception ex2)
                {
                    System.Diagnostics.Debug.WriteLine($"Fatal Android Alarm Error: {ex2.Message}");
                }
            }
        }

        public void CancelAlarm() => CancelAlarmInternal(0);

        public void CancelAlarm(AlarmModel alarm) => CancelAlarmInternal(alarm.GetHashCodeId());

        private void CancelAlarmInternal(int requestCode)
        {
            var intent = new Intent(Platform.AppContext, typeof(AlarmReceiver));
            var pendingIntent = PendingIntent.GetBroadcast(Platform.AppContext, requestCode, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
            var alarmManager = (AlarmManager)Platform.AppContext.GetSystemService(Context.AlarmService);
            alarmManager.Cancel(pendingIntent);
        }
    }
}

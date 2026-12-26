using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Media;
using Android.OS;
using AlarmTray.MAUI.Helpers;

namespace AlarmTray.MAUI.Platforms.Android.Services
{
    /// <summary>
    /// Service au premier plan qui fait sonner l'alarme (lecture unique, garde-fou de 60 s)
    /// et expose un bouton "Arrêter" dans la notification.
    /// Le volume du flux d'alarme du téléphone est géré par VolumeGuard : mode indépendant = volume mémorisé de l'app, restauré à l'arrêt ;
    /// mode lié = volume du téléphone inchangé. Le curseur de chaque alarme agit en plus sur le lecteur.
    /// </summary>
    [Service(Exported = false, ForegroundServiceType = ForegroundService.TypeMediaPlayback)]
    public class AlarmRingService : Service
    {
        public const string ActionStop = "alarmtray.action.STOP";
        private const string ChannelId = "carillon_ring";
        private const int MaxRingSeconds = 60;
        private const string ChimeChannelId = "carillon_chime";

        private MediaPlayer _player;
        private Handler _handler;
        private Action _timeoutAction;
        private string _customSound;

        public override IBinder OnBind(Intent intent) => null;

        public override StartCommandResult OnStartCommand(Intent intent, StartCommandFlags flags, int startId)
        {
            if (intent?.Action == ActionStop)
            {
                StopRinging();
                return StartCommandResult.NotSticky;
            }

            var soundTypeStr = intent?.GetStringExtra("SoundType") ?? "StandardBeep";
            var volume = intent?.GetFloatExtra("Volume", 1.0f) ?? 1.0f;
            var id = intent?.GetIntExtra("Id", 1) ?? 1;
            _customSound = intent?.GetStringExtra("CustomSound");

            var isHourly = intent?.GetBooleanExtra("IsHourly", false) ?? false;
            var notification = BuildNotification(isHourly);
            if (OperatingSystem.IsAndroidVersionAtLeast(29))
                StartForeground(id, notification, ForegroundService.TypeMediaPlayback);
            else
                StartForeground(id, notification);


            // Mode indépendant : volume mémorisé de l'app appliqué ; mode lié : muet si téléphone en silencieux/vibreur
            bool audible = VolumeGuard.PrepareForRing(this, volume, out float gain);
            if (audible && Enum.TryParse<SoundType>(soundTypeStr, out var soundType))
                StartPlayer(soundType, gain, isHourly);
            else
            {
                StopRinging(); // rien a jouer (muet en mode lie) : pas de notification qui traine
                return StartCommandResult.NotSticky;
            }

            // Arrêt automatique pour ne pas sonner indéfiniment
            _handler ??= new Handler(Looper.MainLooper!);
            if (_timeoutAction != null) _handler.RemoveCallbacks(_timeoutAction);
            _timeoutAction = StopRinging;
            // Carillon : simple garde-fou (le service s'arrête de lui-même à la fin du son)
            _handler.PostDelayed(_timeoutAction, MaxRingSeconds * 1000L);

            return StartCommandResult.NotSticky;
        }

        private void StartPlayer(SoundType soundType, float volume, bool isHourly)
        {
            try

            {
                ReleasePlayer();
                var path = SoundHelper.GetPath(soundType, _customSound);
                if (!System.IO.File.Exists(path)) return;

                _player = new MediaPlayer();
                _player.SetDataSource(path);
                _player.SetAudioAttributes(new AudioAttributes.Builder()!
                    .SetUsage(AudioUsageKind.Alarm)!
                    .SetContentType(AudioContentType.Sonification)!
                    .Build()!);
                var v = Math.Clamp(volume, 0f, 1f);
                _player.SetVolume(v, v);
                _player.Looping = false; // une seule lecture, alarme comprise (pour plus long : choisir un son plus long)
                _player.Completion += (s, e) => StopRinging();
                _player.Prepare();
                _player.Start();

            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"AlarmRingService: erreur lecture : {ex.Message}");
                StopRinging();
            }
        }

        private Notification BuildNotification(bool isHourly)
        {
            var nm = (NotificationManager)GetSystemService(NotificationService)!;
            Notification.Builder builder;
            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                var channel = isHourly
                    ? new NotificationChannel(ChimeChannelId, "Carillon horaire", NotificationImportance.Low)
                    : new NotificationChannel(ChannelId, "Carillon", NotificationImportance.High);
                channel.SetSound(null, null); // le son est joué par le lecteur, pas par la notification

                nm.CreateNotificationChannel(channel);
                builder = new Notification.Builder(this, isHourly ? ChimeChannelId : ChannelId);
            }
            else
            {
                builder = new Notification.Builder(this);
            }

            var stopIntent = new Intent(this, typeof(AlarmRingService));
            stopIntent.SetAction(ActionStop);
            var stopPending = PendingIntent.GetService(this, 0, stopIntent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

            // Bouton "Arrêter" (API non obsolète : Notification.Action.Builder)
            var stopAction = new Notification.Action.Builder(global::Android.Graphics.Drawables.Icon.CreateWithResource(this, global::Android.Resource.Drawable.IcMediaPause), "Arrêter", stopPending).Build();

            // Un appui sur la notification ouvre l'application
            var openIntent = new Intent(this, typeof(MainActivity));
            openIntent.SetFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop);
            var openPending = PendingIntent.GetActivity(this, 1, openIntent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

            if (!isHourly) builder.AddAction(stopAction); // pas de bouton Arrêter pour un carillon bref
            return builder
                .SetContentTitle("Carillon")
                .SetContentText(isHourly ? "Carillon" : "L'alarme sonne !")
                .SetSmallIcon(global::AlarmTray.MAUI.Resource.Drawable.ic_notif)
                .SetContentIntent(openPending)
                .SetOngoing(true)
                .SetOnlyAlertOnce(true)
                .Build()!;
        }

        private void ReleasePlayer()
        {
            try { _player?.Stop(); } catch { }
            try { _player?.Release(); } catch { }
            _player = null;
        }

        private void StopRinging()
        {
            if (_timeoutAction != null) _handler?.RemoveCallbacks(_timeoutAction);
            ReleasePlayer();

            VolumeGuard.Restore(this);
            StopForeground(StopForegroundFlags.Remove);
            StopSelf();
        }

        public override void OnDestroy()
        {
            ReleasePlayer();
            VolumeGuard.Restore(this); // filet de sécurité (idempotent)
            base.OnDestroy();
        }
    }
}

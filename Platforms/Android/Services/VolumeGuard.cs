using Android.Content;
using Android.Media;
using AlarmTray.MAUI.Services;

namespace AlarmTray.MAUI.Platforms.Android.Services
{
    /// <summary>
    /// Gère le volume du flux alarme :
    /// - mode indépendant : le curseur de l'alarme (0 à 1) choisit directement un cran du flux alarme
    ///   pendant la sonnerie, puis le volume du téléphone est restauré ;
    /// - mode lié : ne touche à rien (le curseur agit comme gain du lecteur) et signale si le téléphone est en silencieux/vibreur.
    /// </summary>
    public static class VolumeGuard
    {
        private static AudioManager Audio(Context ctx) => (AudioManager)ctx.GetSystemService(Context.AudioService)!;

        public static int Current(Context ctx) => Audio(ctx).GetStreamVolume(global::Android.Media.Stream.Alarm);

        public static int Max(Context ctx) => Audio(ctx).GetStreamMaxVolume(global::Android.Media.Stream.Alarm);

        public static int Min(Context ctx) =>
            OperatingSystem.IsAndroidVersionAtLeast(28) ? Audio(ctx).GetStreamMinVolume(global::Android.Media.Stream.Alarm) : 0;

        /// <summary>Cran du flux alarme correspondant à la position du curseur (0 à 1).</summary>
        public static int IndexFor(Context ctx, double volume)
        {
            int min = Min(ctx), max = Max(ctx);
            int idx = min + (int)Math.Round(Math.Clamp(volume, 0.0, 1.0) * (max - min));
            return Math.Clamp(idx, min, max);
        }

        /// <summary>Vrai si le téléphone est en mode silencieux ou vibreur.</summary>
        public static bool IsSilentOrVibrate(Context ctx) => Audio(ctx).RingerMode != RingerMode.Normal;

        /// <summary>Vrai si une sortie casque (filaire, USB ou Bluetooth) est active.</summary>
        public static bool HeadsetConnected(Context ctx)
        {
            try
            {
                foreach (var d in Audio(ctx).GetDevices(GetDevicesTargets.Outputs)!)

                {
                    if (d.Type == AudioDeviceType.WiredHeadset || d.Type == AudioDeviceType.WiredHeadphones
                        || d.Type == AudioDeviceType.UsbHeadset || d.Type == AudioDeviceType.BluetoothA2dp)
                        return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"VolumeGuard.HeadsetConnected: {ex.Message}");
            }
            return false;
        }

        /// <summary>
        /// À appeler avant de jouer. Retourne false si l'alarme doit rester muette (mode lié + silencieux/vibreur).
        /// gain = gain à appliquer au lecteur : mode lié = curseur ; mode indépendant = 1 (le curseur est déjà dans le cran),
        /// sauf si le volume n'a pas pu être réglé (casque, erreur) : le curseur sert alors de garde-fou.
        /// </summary>
        public static bool PrepareForRing(Context ctx, float volume, out float gain)
        {
            if (VolumeSettings.LinkToPhone)
            {
                gain = Math.Clamp(volume, 0f, 1f);
                return !IsSilentOrVibrate(ctx);
            }

            gain = ApplyAlarmVolume(ctx, volume) ? 1f : Math.Clamp(volume, 0f, 1f);
            return true;
        }

        /// <summary>
        /// Mode indépendant : règle le flux alarme sur le cran du curseur, en gardant de quoi restaurer.
        /// Retourne true si le cran est en place. Peut être rappelée pendant une session (idempotent).
        /// </summary>
        public static bool ApplyAlarmVolume(Context ctx, double volume)
        {
            try
            {
                // Jamais de volume forcé dans les oreilles
                if (HeadsetConnected(ctx)) { global::Android.Util.Log.Warn("VolumeGuard", "casque detecte : volume non force"); return false; }

                var audio = Audio(ctx);
                int cur = audio.GetStreamVolume(global::Android.Media.Stream.Alarm);
                int target = IndexFor(ctx, volume);

                // Ne pas écraser un état à restaurer laissé par un plantage ou une session en cours : il contient le vrai volume du téléphone
                if (VolumeSettings.PendingRestore < 0) VolumeSettings.PendingRestore = cur;
                VolumeSettings.AppliedIndex = target;


                if (cur != target)
                    audio.SetStreamVolume(global::Android.Media.Stream.Alarm, target, VolumeNotificationFlags.RemoveSoundAndVibrate);
                return audio.GetStreamVolume(global::Android.Media.Stream.Alarm) == target;
            }
            catch (Exception ex)
            {
                // Ex : SecurityException en mode Ne pas déranger sur certaines versions
                global::Android.Util.Log.Error("VolumeGuard", "ApplyAlarmVolume exception : " + ex);
                return false;
            }
        }

        /// <summary>
        /// Restaure le volume du téléphone, sauf si l'utilisateur l'a changé à la main
        /// pendant la sonnerie (son choix est alors respecté).
        /// </summary>
        public static void Restore(Context ctx, bool force = false)
        {
            try
            {
                int pending = VolumeSettings.PendingRestore;
                if (pending < 0) return;

                var audio = Audio(ctx);
                if (force || audio.GetStreamVolume(global::Android.Media.Stream.Alarm) == VolumeSettings.AppliedIndex)
                    audio.SetStreamVolume(global::Android.Media.Stream.Alarm, pending, VolumeNotificationFlags.RemoveSoundAndVibrate);

                VolumeSettings.PendingRestore = -1;
                VolumeSettings.AppliedIndex = -1;
            }
            catch (Exception ex)

            {
                System.Diagnostics.Debug.WriteLine($"VolumeGuard.Restore: {ex.Message}");
            }
        }
    }
}

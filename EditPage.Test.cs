using System.Collections.ObjectModel;
using System.Linq;
using AlarmTray.MAUI.Helpers;
using AlarmTray.MAUI.Models;
using AlarmTray.MAUI.Services;
#if ANDROID
using AlarmTray.MAUI.Platforms.Android.Services;
#endif

namespace AlarmTray.MAUI
{
    // Bouton TESTER et reglage du volume en direct
    public partial class EditPage
    {
        private CancellationTokenSource _testCts;

#if ANDROID
        private global::Android.Media.MediaPlayer _testPlayer;
        private AlarmModel _testAlarm;
        // Session de test : cran de volume de l'alarme maintenu jusqu'à l'arrêt ou l'expiration (30 s), même si le son est court
        private bool _testActive;

        private void StopTest()
        {
            _testCts?.Cancel();

            _testCts = null;
            try { _testPlayer?.Stop(); } catch { }
            try { _testPlayer?.Release(); } catch { }
            _testPlayer = null;
            _testAlarm = null;
            if (!VolumeSettings.LinkToPhone)
                VolumeGuard.Restore(global::Android.App.Application.Context, force: true);
            _testActive = false;
        }

        private async Task ExpireTestAsync(CancellationTokenSource cts)
        {
            try
            {
                await Task.Delay(30000, cts.Token);
                StopTest();

                ShowStatus("Test terminé");
            }
            catch (TaskCanceledException) { /* session prolongée ou arrêtée */ }
        }

        // Applique le volume de l'alarme selon le mode et retourne le gain du lecteur
        private static float ApplyTestVolume(global::Android.Content.Context ctx, double volume)
        {
            float v = (float)Math.Clamp(volume, 0.0, 1.0);
            if (VolumeSettings.LinkToPhone) return v;
            return VolumeGuard.ApplyAlarmVolume(ctx, volume) ? 1f : v;
        }
#endif

        private async void OnTestSoundClicked(object sender, EventArgs e)
        {

            if (sender is Button btn && btn.BindingContext is AlarmModel alarm)
            {
                await SoundHelper.EnsureSoundsGeneratedAsync();

#if ANDROID
                // Appui pendant la lecture : arrête le test
                if (_testPlayer != null)
                {
                    StopTest();
                    ShowStatus("Test arrêté");
                    return;
                }

                var ctx = global::Android.App.Application.Context;
                var path = SoundHelper.GetPath(alarm.Sound, alarm.ActiveCustomSound);
                if (!File.Exists(path)) return;


                // Mode lié : même règle que le service (muet si silencieux ou vibreur)
                if (VolumeSettings.LinkToPhone && VolumeGuard.IsSilentOrVibrate(ctx))
                {
                    ShowStatus("Téléphone en silencieux ou vibreur : en mode lié, l'alarme resterait muette");
                    return;
                }

                try
                {
                    // Le curseur de l'alarme règle le volume réel (mode indépendant) ; restauré à l'arrêt du test
                    float gain = ApplyTestVolume(ctx, alarm.Volume);
                    _testActive = true;
                    _testAlarm = alarm;

                    var player = new global::Android.Media.MediaPlayer();

                    player.SetDataSource(path);
                    player.SetAudioAttributes(new global::Android.Media.AudioAttributes.Builder()
                        .SetUsage(global::Android.Media.AudioUsageKind.Alarm)
                        .SetContentType(global::Android.Media.AudioContentType.Sonification)
                        .Build());
                    player.SetVolume(gain, gain);
                    player.Looping = false; // son réel, une seule lecture (comme le déclenchement)
                    player.Completion += (s, args) => MainThread.BeginInvokeOnMainThread(() =>
                    {
                        if (_testPlayer != player) return;
                        try { player.Release(); } catch { }
                        _testPlayer = null;
                        if (VolumeSettings.LinkToPhone)
                        {
                            StopTest();
                            ShowStatus("Test terminé");

                        }
                        else
                        {
                            ShowStatus("Son terminé : bouge le curseur pour régler, TESTER rejoue le son");
                        }
                    });
                    player.Prepare();
                    player.Start();
                    _testPlayer = player;

                    _testCts?.Cancel();
                    var cts = new CancellationTokenSource();
                    _testCts = cts;
                    _ = ExpireTestAsync(cts);

                    ShowStatus(VolumeSettings.LinkToPhone

                        ? "Test en cours (volume du téléphone × curseur)"
                        : $"Test en cours : volume d'alarme {VolumeGuard.Current(ctx)}/{VolumeGuard.Max(ctx)}. Bouge le curseur pour régler");

                    await btn.ScaleToAsync(1.2, 100);
                    await btn.ScaleToAsync(1.0, 100);
                }
                catch (Exception ex)
                {
                    StopTest();
                    await DisplayAlertAsync("Erreur Test", ex.Message, "OK");
                }
#endif
            }
        }

        // Pendant une session de test, le curseur de l'alarme testée règle le volume en direct

        private void OnVolumeSliderChanged(object sender, ValueChangedEventArgs e)
        {
#if ANDROID
            if (!_testActive || sender is not Slider s || s.BindingContext is not AlarmModel alarm || alarm != _testAlarm) return;
            var ctx = global::Android.App.Application.Context;
            float gain = ApplyTestVolume(ctx, e.NewValue);
            try { _testPlayer?.SetVolume(gain, gain); } catch { }
            if (!VolumeSettings.LinkToPhone)
                ShowStatus($"Volume d'alarme {VolumeGuard.Current(ctx)}/{VolumeGuard.Max(ctx)}");
#endif
        }
    }
}

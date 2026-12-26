using AlarmTray.MAUI.Helpers;

namespace AlarmTray.MAUI
{
    // Choix d'un fichier audio du telephone (alarmes seulement) ; l'app en garde une copie
    public partial class EditPage
    {
        private static readonly string[] AudioExtensions = { ".mp3", ".m4a", ".aac", ".ogg", ".wav", ".flac" };


        private void RefreshSound()
        {
            bool custom = !_alarm.IsHourlyMode && !string.IsNullOrEmpty(_alarm.CustomSoundFile);
            soundPicker.IsVisible = !custom;
            fileButton.IsVisible = !_alarm.IsHourlyMode;
            customLabel.IsVisible = custom;
            clearButton.IsVisible = custom;
            customLabel.Text = $"🎵 {_alarm.CustomSoundName}";
        }

        private void OnClearSoundClicked(object sender, EventArgs e)
        {
#if ANDROID
            if (_testActive) StopTest();
#endif
            _alarm.CustomSoundFile = "";

            _alarm.CustomSoundName = "";
            RefreshSound();
        }

        private async void OnPickSoundClicked(object sender, EventArgs e)
        {
#if ANDROID
            if (_testActive) StopTest();
            try
            {
                var types = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.Android, new[] { "audio/*" } }
                });
                var picked = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Choisir un son", FileTypes = types });
                if (picked == null) return;


                var ext = Path.GetExtension(picked.FileName).ToLowerInvariant();
                if (!AudioExtensions.Contains(ext))
                {
                    await DisplayAlertAsync("Format non pris en charge", "Choisis un fichier mp3, m4a, aac, ogg, wav ou flac.", "OK");
                    return;
                }

                var name = Guid.NewGuid().ToString("N") + ext;
                var target = SoundHelper.GetCustomPath(name);
                using (var input = await picked.OpenReadAsync())
                using (var output = File.Create(target))
                    await input.CopyToAsync(output);

                // Refuse un fichier illisible : sinon l'alarme resterait muette
                try

                {
                    using var player = new global::Android.Media.MediaPlayer();
                    player.SetDataSource(target);
                    player.Prepare();
                    player.Release();
                }
                catch
                {
                    File.Delete(target);
                    throw;
                }

                _alarm.CustomSoundFile = name;
                _alarm.CustomSoundName = picked.FileName;
                RefreshSound();
            }

            catch (Exception ex)
            {
                await DisplayAlertAsync("Fichier illisible", ex.Message, "OK");
            }
#endif
        }
    }
}

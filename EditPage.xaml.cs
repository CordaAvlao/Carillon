using System.Text.Json;
using AlarmTray.MAUI.Models;

using AlarmTray.MAUI.Services;

namespace AlarmTray.MAUI
{
    // Reglage d'une alarme ou d'un carillon, sur une copie : rien n'est applique sans ENREGISTRER
    public partial class EditPage : ContentPage
    {
        private readonly IAlarmService _alarmService;
        private readonly AlarmModel _alarm;

        public EditPage(IAlarmService alarmService, AlarmModel source, bool isNew)
        {
            InitializeComponent();
            _alarmService = alarmService;
            _alarm = JsonSerializer.Deserialize<AlarmModel>(JsonSerializer.Serialize(source));
            _alarm.IsDirty = isNew;

            BindingContext = _alarm;
            deleteButton.IsVisible = !isNew;
            if (isNew) backButton.Text = "← Ajouter";
            RefreshMode();
        }

        private void RefreshMode()
        {
            alarmButton.BackgroundColor = Color.FromArgb(_alarm.IsHourlyMode ? "#1F1D2E" : "#7C4DFF");
            chimeButton.BackgroundColor = Color.FromArgb(_alarm.IsHourlyMode ? "#7C4DFF" : "#1F1D2E");
            RefreshSound();
        }

        private void OnModeClicked(object sender, EventArgs e)
        {
            _alarm.IsHourlyMode = sender == chimeButton;
            RefreshMode();

        }

        private void OnDayClicked(object sender, EventArgs e)
        {
            if (sender is Button b && Enum.TryParse<DayOfWeek>(b.CommandParameter as string, out var day))
                _alarm.ToggleDay(day);
        }

        private async void OnSaveClicked(object sender, EventArgs e)
        {
            if (_alarm.Days.Count == 0)
            {
                await DisplayAlertAsync("Valeur invalide", "Sélectionne au moins un jour d'activation.", "OK");
                return;
            }
            if (_alarm.IsHourlyMode)

            {
                _alarm.StartTime = new TimeSpan(_alarm.StartTime.Hours, 0, 0);
                _alarm.EndTime = new TimeSpan(_alarm.EndTime.Hours, 0, 0);
            }
            var saved = (await AlarmStorageService.LoadAlarmsAsync()).ToList();
            var conflict = AlarmSchedule.FindConflict(_alarm, saved);
            if (conflict != null)
            {
                await DisplayAlertAsync("Doublon", conflict, "OK");
                return;
            }

            int index = saved.FindIndex(a => a.Id == _alarm.Id);
            if (index >= 0) saved[index] = _alarm; else saved.Add(_alarm);

            if (_alarm.IsEnabled) _alarmService.ScheduleAlarm(_alarm);

            else _alarmService.CancelAlarm(_alarm);

            await AlarmStorageService.SaveAlarmsAsync(saved);
            _alarm.IsDirty = false;
            await Navigation.PopAsync();
        }

        private async void OnDeleteClicked(object sender, EventArgs e)
        {
            if (!await DisplayAlertAsync("Confirmation", "Supprimer cette alarme ?", "Oui", "Non")) return;

            var saved = (await AlarmStorageService.LoadAlarmsAsync()).ToList();
            saved.RemoveAll(a => a.Id == _alarm.Id);
            _alarmService.CancelAlarm(_alarm);
            await AlarmStorageService.SaveAlarmsAsync(saved);
            await Navigation.PopAsync();

        }

        private async void OnBackClicked(object sender, EventArgs e) => await CloseAsync();

        protected override bool OnBackButtonPressed()
        {
            _ = CloseAsync();
            return true;
        }

        private async Task CloseAsync()
        {
            if (_alarm.IsDirty && !await DisplayAlertAsync("Modifications non enregistrées", "Quitter sans enregistrer ?", "Quitter", "Rester"))
                return;
            await Navigation.PopAsync();
        }


        protected override void OnDisappearing()
        {
            base.OnDisappearing();
#if ANDROID
            if (_testActive) StopTest(); // restaure le volume du telephone
#endif
        }

        private void ShowStatus(string message)
        {
            statusLabel.Text = message;
        }
    }
}

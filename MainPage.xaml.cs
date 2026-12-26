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
    public partial class MainPage : ContentPage
    {
        private readonly IAlarmService _alarmService;
        public ObservableCollection<AlarmModel> Alarms { get; set; } = new ObservableCollection<AlarmModel>();

        // IAlarmService est injecté par le conteneur MAUI (voir MauiProgram)
        public MainPage(IAlarmService alarmService)
        {
            InitializeComponent();
            _alarmService = alarmService;
            BindingContext = this;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            
            // Generate sounds if needed
            await SoundHelper.EnsureSoundsGeneratedAsync();
            
            // Load persistent alarms
            var savedAlarms = await AlarmStorageService.LoadAlarmsAsync();
            // Rien n'est efface si la liste est vide (lecture en echec possible)
            if (savedAlarms.Any()) SoundHelper.DeleteUnusedCustomSounds(savedAlarms.Select(a => a.CustomSoundFile));
            Alarms.Clear();
            foreach (var alarm in savedAlarms)
            {
                Alarms.Add(alarm);
                // Reprogramme au lancement : couvre mise à jour de l'app, changement d'heure, alarmes purgées par le système
                if (alarm.IsEnabled) _alarmService.ScheduleAlarm(alarm);

                alarm.IsDirty = false; // etat propre apres chargement : Enregistrer n'apparait qu'apres une vraie modification
            }


        }

        private async void OnCardTapped(object sender, TappedEventArgs e)
        {
            if (sender is BindableObject b && b.BindingContext is AlarmModel alarm && Navigation.NavigationStack.Count == 1)
                await Navigation.PushAsync(new EditPage(_alarmService, alarm, isNew: false));
        }

        private async void OnAddAlarmClicked(object sender, EventArgs e)

        {
            if (Navigation.NavigationStack.Count > 1) return;
            var alarm = new AlarmModel { Time = new TimeSpan((DateTime.Now.Hour + 1) % 24, DateTime.Now.Minute, 0) };
            await Navigation.PushAsync(new EditPage(_alarmService, alarm, isNew: true));
        }

        private async void OnSettingsClicked(object sender, EventArgs e)
        {
            if (Navigation.NavigationStack.Count == 1) await Navigation.PushAsync(new SettingsPage());
        }

        private readonly SemaphoreSlim _toggleLock = new SemaphoreSlim(1, 1);

        // ON/OFF applique sans ENREGISTRER : seul cet etat est ecrit, les autres modifications en cours ne le sont pas
        private async void OnEnabledToggled(object sender, ToggledEventArgs e)
        {
            if (sender is not Switch sw || sw.BindingContext is not AlarmModel alarm) return;

            await _toggleLock.WaitAsync();
            try
            {
                var saved = await AlarmStorageService.LoadAlarmsAsync();
                var stored = saved.FirstOrDefault(a => a.Id == alarm.Id);
                // Alarme jamais enregistree, ou simple affichage de la valeur deja connue
                if (stored == null || stored.IsEnabled == alarm.IsEnabled) return;

                stored.IsEnabled = alarm.IsEnabled;
                if (stored.IsEnabled)
                {
                    var conflict = AlarmSchedule.FindConflict(stored, saved);
                    if (conflict != null)
                    {
                        alarm.IsEnabled = false;
                        await DisplayAlertAsync("Doublon", conflict, "OK");
                        return;
                    }
                    _alarmService.ScheduleAlarm(stored);
                }
                else
                {
                    _alarmService.CancelAlarm(stored);
                }

                await AlarmStorageService.SaveAlarmsAsync(saved);
                ShowStatus(stored.IsEnabled ? "Activé" : "Désactivé");
            }
            finally
            {
                _toggleLock.Release();
            }
        }

        private void ShowStatus(string message)
        {
            var label = this.FindByName<Label>("statusLabel");
            if (label != null)
            {
                label.Text = message;
                if (Application.Current.Resources.TryGetValue("Tertiary", out var color))
                    label.TextColor = (Color)color;
            }
        }
    }
}

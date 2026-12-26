using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using AlarmTray.MAUI.Helpers;

namespace AlarmTray.MAUI.Models
{
    public class AlarmModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = "") =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        // Choix des heures rondes du carillon (l'index est l'heure)
        public static List<string> HourLabels { get; } = Enumerable.Range(0, 24).Select(h => $"{h:00} h").ToList();

        private string id = Guid.NewGuid().ToString();
        public string Id { get => id; set { id = value; OnPropertyChanged(); } }

        private TimeSpan time = new TimeSpan(8, 0, 0);
        public TimeSpan Time 
        { 
            get => time; 
            set 
            { 
                if (time == value) return; time = value; 
                OnPropertyChanged(); 

 IsDirty = true;
            } 
        }


        private SoundType sound = SoundType.StandardBeep;
        public SoundType Sound 
        { 
            get => sound; 
            set { if (sound == value) return; sound = value; OnPropertyChanged(); IsDirty = true; } 
        }

        private double volume = 1.0;
        public double Volume 
        { 
            get => volume; 
            set { if (volume == value) return; volume = value; OnPropertyChanged(); IsDirty = true; } 
        }

        private bool isEnabled = true;
        public bool IsEnabled 
        { 
            get => isEnabled; 
            set { if (isEnabled == value) return; isEnabled = value; OnPropertyChanged(); } // applique tout de suite (OnEnabledToggled)
        }

        private string label = "Alarme";
        public string Label 
        { 
            get => label; 
            set { if (label == value) return; label = value; OnPropertyChanged(); IsDirty = true; } 
        }
        
        // Days selection
        private List<DayOfWeek> days = new List<DayOfWeek> { 
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, 
            DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday 
        };
        public List<DayOfWeek> Days { get => days; set { days = value; OnPropertyChanged(); } }

        // Hourly mode
        private bool isHourlyMode = false;
        public bool IsHourlyMode 
        { 
            get => isHourlyMode; 
            set { if (isHourlyMode == value) return; isHourlyMode = value; OnPropertyChanged(); OnPropertyChanged(nameof(CrossesMidnight)); IsDirty = true; } 
        }
        
        // ... (StartTime and EndTime omit for brevity or I should update them too)
        private TimeSpan startTime = new TimeSpan(8, 0, 0);
        public TimeSpan StartTime 
        { 
            get => startTime; 
            set { if (startTime == value) return; startTime = value; OnPropertyChanged(); OnPropertyChanged(nameof(SelectedStartHour)); OnPropertyChanged(nameof(CrossesMidnight)); IsDirty = true; } 
        }

        private TimeSpan endTime = new TimeSpan(23, 0, 0);
        public TimeSpan EndTime 
        { 
            get => endTime; 
            set { if (endTime == value) return; endTime = value; OnPropertyChanged(); OnPropertyChanged(nameof(SelectedEndHour)); OnPropertyChanged(nameof(CrossesMidnight)); IsDirty = true; } 
        }

        [JsonIgnore]
        public int SelectedStartHour
        {
            get => StartTime.Hours;
            set { if (value >= 0 && value < 24 && value != StartTime.Hours) StartTime = new TimeSpan(value, 0, 0); }
        }

        [JsonIgnore]
        public int SelectedEndHour
        {
            get => EndTime.Hours;
            set { if (value >= 0 && value < 24 && value != EndTime.Hours) EndTime = new TimeSpan(value, 0, 0); }
        }


        // Fichier audio du telephone (alarmes seulement) : copie dans Custom, et nom d'origine
        private string customSoundFile = "";
        public string CustomSoundFile
        {
            get => customSoundFile;
            set { if (customSoundFile == value) return; customSoundFile = value; OnPropertyChanged(); IsDirty = true; }
        }
        public string CustomSoundName { get; set; } = "";

        [JsonIgnore]
        public string ActiveCustomSound => IsHourlyMode ? "" : CustomSoundFile;


        // Textes de la liste principale
        [JsonIgnore]
        public string Headline => IsHourlyMode ? $"{StartTime.Hours:00} h – {EndTime.Hours:00} h" : $"{Time:hh\\:mm}";

        [JsonIgnore]
        public string Summary => $"{(IsHourlyMode ? "🕒 Carillon" : "⏰ " + Label)} · {DaysText} · {(string.IsNullOrEmpty(ActiveCustomSound) ? Sound.ToString() : CustomSoundName)}";

        private string DaysText

        {
            get
            {
                string[] names = { "dim", "lun", "mar", "mer", "jeu", "ven", "sam" };
                var days = Days.Distinct().OrderBy(d => ((int)d + 6) % 7).ToList();
                if (days.Count == 7) return "tous les jours";
                if (days.Count == 5 && !days.Contains(DayOfWeek.Saturday) && !days.Contains(DayOfWeek.Sunday)) return "lun à ven";
                return string.Join(", ", days.Select(d => names[(int)d]));
            }
        }

        // Helper for UI
        private bool isDirty = false;
        [JsonIgnore]
        public bool IsDirty { get => isDirty; set { isDirty = value; OnPropertyChanged(); } }

        /// <summary>Vrai si le carillon se termine le lendemain de son début (ex : 23:00 à 02:00).</summary>
        [JsonIgnore]
        public bool CrossesMidnight => IsHourlyMode && EndTime.Hours < StartTime.Hours;


        public bool IsMonday { get => Days.Contains(DayOfWeek.Monday); }
        public bool IsTuesday { get => Days.Contains(DayOfWeek.Tuesday); }
        public bool IsWednesday { get => Days.Contains(DayOfWeek.Wednesday); }
        public bool IsThursday { get => Days.Contains(DayOfWeek.Thursday); }
        public bool IsFriday { get => Days.Contains(DayOfWeek.Friday); }
        public bool IsSaturday { get => Days.Contains(DayOfWeek.Saturday); }
        public bool IsSunday { get => Days.Contains(DayOfWeek.Sunday); }

        public bool IsDayEnabled(DayOfWeek day) => Days.Contains(day);

        public void ToggleDay(DayOfWeek day)
        {
            var newList = new List<DayOfWeek>(Days);
            if (newList.Contains(day))
                newList.Remove(day);
            else
                newList.Add(day);
            
            Days = newList; // Setter calls OnPropertyChanged(nameof(Days))
            
            // Notify all individual boolean properties
            OnPropertyChanged(nameof(IsMonday));
            OnPropertyChanged(nameof(IsTuesday));
            OnPropertyChanged(nameof(IsWednesday));
            OnPropertyChanged(nameof(IsThursday));
            OnPropertyChanged(nameof(IsFriday));
            OnPropertyChanged(nameof(IsSaturday));
            OnPropertyChanged(nameof(IsSunday));
            
            IsDirty = true;
        }

        // Generate a unique integer ID from the GUID for Android PendingIntents
        // Deterministic: won't change after app restart
        public int GetStableId()
        {
            if (string.IsNullOrEmpty(Id)) return 0;
            
            // Simple deterministic hash for string
            unchecked
            {
                int hash = 23;
                foreach (char c in Id)
                {
                    hash = hash * 31 + c;
                }
                return hash;
            }
        }

        public int GetHashCodeId()
        {
            return GetStableId();
        }

        // Helper to get next occurrence
        // Retourne null si aucun jour n'est actif
        public DateTime? GetNextOccurrence() => AlarmSchedule.Next(this, DateTime.Now);
    }
}

using System.Globalization;

namespace AlarmTray.MAUI.Models
{
    /// <summary>
    /// Calcul unique du prochain déclenchement d'une alarme + détection des doublons.
    /// Utilisé par le service de programmation ET par le receiver, pour éviter toute dérive
    /// (on ne part jamais de l'heure réelle de déclenchement, mais de l'horaire théorique).
    /// Un carillon peut chevaucher minuit (ex : 23:00 à 02:00 = 23h, 0h, 1h, 2h) :
    /// les jours cochés sont ceux du jour de début.
    /// </summary>
    public static class AlarmSchedule
    {

        /// <summary>Nombre de sonneries d'un carillon (début et fin inclus, minutes ignorées).</summary>
        public static int ChimeCount(AlarmModel alarm)
        {
            int start = alarm.StartTime.Hours, end = alarm.EndTime.Hours;
            return ((end - start + 24) % 24) + 1;
        }

        /// <summary>Heures rondes d'un carillon, dans l'ordre (de 0 à 23, avec passage par minuit si besoin).</summary>
        public static IEnumerable<int> ChimeHours(AlarmModel alarm)
        {
            int start = alarm.StartTime.Hours;
            int n = ChimeCount(alarm);
            for (int i = 0; i < n; i++) yield return (start + i) % 24;
        }

        /// <summary>Retourne le prochain déclenchement strictement après "now", ou null si aucun jour n'est actif.</summary>

        public static DateTime? Next(AlarmModel alarm, DateTime now)
        {
            if (alarm.Days == null || alarm.Days.Count == 0) return null;

            // Hier compris : un carillon commencé hier soir peut encore sonner après minuit
            for (int offset = -1; offset <= 7; offset++)
            {
                DateTime day = now.Date.AddDays(offset);
                if (!alarm.Days.Contains(day.DayOfWeek)) continue;

                if (alarm.IsHourlyMode)
                {
                    int start = alarm.StartTime.Hours;
                    int n = ChimeCount(alarm);
                    for (int i = 0; i < n; i++)
                    {

                        DateTime slot = day.AddHours(start + i);
                        if (slot > now) return slot;
                    }
                }
                else
                {
                    DateTime t = day.Add(alarm.Time);
                    if (t > now) return t;
                }
            }
            return null;
        }

        private static bool IsOnTheHour(TimeSpan t) => t.Minutes == 0 && t.Seconds == 0;

        // Créneaux (jour, heure) occupés : un carillon occupe chaque heure ronde de sa plage,

        // une alarme n'occupe un créneau que si elle sonne pile sur une heure ronde.
        private static HashSet<(DayOfWeek, int)> Slots(AlarmModel a)
        {
            var set = new HashSet<(DayOfWeek, int)>();
            foreach (var d in a.Days)
            {
                if (a.IsHourlyMode)
                {
                    int start = a.StartTime.Hours;
                    int n = ChimeCount(a);
                    for (int i = 0; i < n; i++)
                        set.Add(((DayOfWeek)(((int)d + (start + i) / 24) % 7), (start + i) % 24));
                }
                else if (IsOnTheHour(a.Time))
                {
                    set.Add((d, a.Time.Hours));

                }
            }
            return set;
        }

        /// <summary>
        /// Cherche un doublon avec les autres alarmes actives (même jour et même heure ronde) :
        /// carillon contre carillon, ou carillon contre alarme pile sur une heure ronde.
        /// Retourne un message, ou null s'il n'y a pas de conflit.
        /// </summary>
        public static string FindConflict(AlarmModel alarm, IEnumerable<AlarmModel> others)
        {
            if (!alarm.IsEnabled || alarm.Days == null) return null;
            var mine = Slots(alarm);

            foreach (var other in others)

            {
                if (other == null || other.Id == alarm.Id || !other.IsEnabled || other.Days == null) continue;
                if (!alarm.IsHourlyMode && !other.IsHourlyMode) continue; // deux alarmes : permis

                var common = mine.Intersect(Slots(other)).OrderBy(s => s.Item1).ThenBy(s => s.Item2).ToList();
                if (common.Count > 0)
                {
                    string day = CultureInfo.GetCultureInfo("fr-FR").DateTimeFormat.GetDayName(common[0].Item1);
                    string kind = other.IsHourlyMode ? "carillon" : "alarme";
                    return $"Doublon avec le {kind} « {other.Label} » : il sonne déjà {day} à {common[0].Item2:00}:00.";
                }
            }
            return null;
        }
    }
}


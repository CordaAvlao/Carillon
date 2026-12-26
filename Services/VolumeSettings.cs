namespace AlarmTray.MAUI.Services
{
    /// <summary>
    /// Réglages de volume persistants (Preferences).
    /// -1 = valeur non définie.
    /// </summary>
    public static class VolumeSettings
    {
        /// <summary>false = le curseur de chaque alarme règle le vrai volume d'alarme (défaut) ; true = lié au volume et au mode silencieux du téléphone.</summary>
        public static bool LinkToPhone

        {
            get => Preferences.Get(nameof(LinkToPhone), false);
            set => Preferences.Set(nameof(LinkToPhone), value);
        }

        /// <summary>Volume du téléphone à restaurer après une sonnerie. -1 = rien à restaurer.</summary>
        public static int PendingRestore
        {
            get => Preferences.Get(nameof(PendingRestore), -1);
            set => Preferences.Set(nameof(PendingRestore), value);
        }

        /// <summary>Index appliqué par l'app pendant la sonnerie (sert à détecter un réglage manuel).</summary>
        public static int AppliedIndex
        {
            get => Preferences.Get(nameof(AppliedIndex), -1);

            set => Preferences.Set(nameof(AppliedIndex), value);
        }
    }
}

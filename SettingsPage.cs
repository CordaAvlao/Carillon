using AlarmTray.MAUI.Services;

namespace AlarmTray.MAUI
{
    public class SettingsPage : ContentPage
    {
        public SettingsPage()
        {
            Shell.SetNavBarIsVisible(this, false);
            SafeAreaEdges = SafeAreaEdges.All;
            BackgroundColor = Color.FromArgb("#11101C");

            var back = new Button { Text = "← Paramètres", FontSize = 20, BackgroundColor = Colors.Transparent, TextColor = Colors.White, HorizontalOptions = LayoutOptions.Start };

            back.Clicked += async (s, e) => await Navigation.PopAsync();

            var link = new Switch { IsToggled = VolumeSettings.LinkToPhone, HorizontalOptions = LayoutOptions.Start };
            link.Toggled += (s, e) => VolumeSettings.LinkToPhone = e.Value;

            Content = new VerticalStackLayout
            {
                Padding = 20,
                Spacing = 12,
                Children =
                {
                    back,
                    new Label { Text = "Lier au volume et au mode silencieux du téléphone", TextColor = Colors.White },
                    link,
                    new Label { Text = "Désactivé : le curseur de chaque alarme règle le volume d'alarme. Activé : muet en silencieux ou vibreur.", FontSize = 12, TextColor = Colors.Gray }
                }

            };
        }
    }
}

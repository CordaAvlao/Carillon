namespace AlarmTray.MAUI;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	// Remplace Application.MainPage (obsolete) : la fenetre racine est creee ici
	protected override Window CreateWindow(IActivationState activationState) => new Window(new AppShell());
}

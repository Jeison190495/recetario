using Microsoft.Extensions.DependencyInjection;

namespace Recetario.App;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();

		// Tema oscuro fijo: la paleta de Colors.xaml está diseñada para Dark
		// (azul petróleo + acentos azul/verde/amarillo).
		Current.UserAppTheme = AppTheme.Dark;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell());
	}
}
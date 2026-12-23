using Recetario.App.ViewModels;

namespace Recetario.App.Vistas;

/// <summary>
/// Pantalla de aprobación de precios de internet. Al aparecer, lanza la
/// búsqueda para todos los ingredientes (usa la config de Ajustes).
/// </summary>
public partial class PreciosInternetPage : ContentPage
{
    public PreciosInternetPage(PreciosInternetViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        ((PreciosInternetViewModel)BindingContext).BuscarCommand.Execute(null);
    }
}

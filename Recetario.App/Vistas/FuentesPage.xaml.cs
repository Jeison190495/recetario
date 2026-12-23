using Recetario.App.ViewModels;

namespace Recetario.App.Vistas;

/// <summary>
/// Code-behind mínimo: solo resuelve el ViewModel por DI.
/// Recarga la lista cada vez que la página aparece (OnAppearing).
/// </summary>
public partial class FuentesPage : ContentPage
{
    public FuentesPage(FuentesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Al volver de crear una receta, la lista de fuentes puede haber cambiado.
        if (BindingContext is FuentesViewModel viewModel)
        {
            viewModel.CargarFuentesCommand.Execute(null);
        }
    }
}

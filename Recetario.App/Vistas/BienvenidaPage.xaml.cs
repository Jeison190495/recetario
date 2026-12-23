using Recetario.App.ViewModels;

namespace Recetario.App.Vistas;

/// <summary>
/// Code-behind mínimo: solo resuelve el ViewModel por DI.
/// </summary>
public partial class BienvenidaPage : ContentPage
{
    public BienvenidaPage(BienvenidaViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}

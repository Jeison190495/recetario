using Recetario.App.ViewModels;

namespace Recetario.App.Vistas;

/// <summary>
/// Code-behind mínimo: solo resuelve el ViewModel por DI.
/// </summary>
public partial class DetalleRecetaPage : ContentPage
{
    public DetalleRecetaPage(DetalleRecetaViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}

using Recetario.App.ViewModels;

namespace Recetario.App.Vistas;

/// <summary>
/// Code-behind mínimo: solo resuelve el ViewModel por DI.
/// </summary>
public partial class EditarRecetaPage : ContentPage
{
    public EditarRecetaPage(EditarRecetaViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}

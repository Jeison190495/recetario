using Recetario.App.ViewModels;

namespace Recetario.App.Vistas;

/// <summary>
/// Code-behind mínimo: solo resuelve el ViewModel por DI.
/// </summary>
public partial class EditarEmpaquePage : ContentPage
{
    public EditarEmpaquePage(EditarEmpaqueViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}

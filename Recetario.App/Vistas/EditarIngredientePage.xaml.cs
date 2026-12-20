using Recetario.App.ViewModels;

namespace Recetario.App.Vistas;

/// <summary>
/// Code-behind mínimo: solo resuelve el ViewModel por DI.
/// </summary>
public partial class EditarIngredientePage : ContentPage
{
    public EditarIngredientePage(EditarIngredienteViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}

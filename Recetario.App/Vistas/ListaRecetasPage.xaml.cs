using Recetario.App.ViewModels;

namespace Recetario.App.Vistas;

/// <summary>
/// Code-behind mínimo: solo resuelve el ViewModel por DI.
/// Toda la lógica vive en ListaRecetasViewModel.
/// </summary>
public partial class ListaRecetasPage : ContentPage
{
    public ListaRecetasPage(ListaRecetasViewModel viewModel)
    {

        InitializeComponent();
        BindingContext = viewModel;
    }
}

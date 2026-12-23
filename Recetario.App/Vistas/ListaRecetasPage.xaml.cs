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

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Al volver de crear/editar una receta, Shell muestra esta misma
        // página (ya estaba en el stack) y NO la vuelve a crear, así que
        // sin esto la lista quedaría desactualizada.
        if (BindingContext is ListaRecetasViewModel viewModel)
        {
            viewModel.CargarRecetasCommand.Execute(null);
        }
    }
}

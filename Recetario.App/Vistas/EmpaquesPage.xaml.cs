using Recetario.App.ViewModels;

namespace Recetario.App.Vistas;

/// <summary>
/// Code-behind mínimo: solo resuelve el ViewModel por DI.
/// </summary>
public partial class EmpaquesPage : ContentPage
{
    public EmpaquesPage(EmpaquesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Al volver de crear/editar/eliminar un empaque, Shell muestra esta
        // misma página (ya estaba en el stack) y NO la vuelve a crear, así
        // que sin esto la lista quedaría desactualizada.
        if (BindingContext is EmpaquesViewModel viewModel)
        {
            viewModel.CargarEmpaquesCommand.Execute(null);
        }
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Recetario.App.Servicios;
using Recetario.Core;

namespace Recetario.App.ViewModels;

/// <summary>
/// Lista del catálogo de empaques. Mismo patrón que IngredientesViewModel:
/// tap en la tarjeta abre la edición, botón inferior crea uno nuevo.
/// </summary>
public partial class EmpaquesViewModel : ViewModelBase
{
    private readonly ServicioEmpaques servicioEmpaques;

    [ObservableProperty]
    private List<Empaque> empaques = [];

    [ObservableProperty]
    private string mensajeVacio = "No hay empaques todavía.\n¡Agrega el primero con el botón de abajo!";

    public EmpaquesViewModel(ServicioEmpaques servicioEmpaques)
    {
        this.servicioEmpaques = servicioEmpaques;
    }

    /// <summary>Carga la lista de empaques.</summary>
    [RelayCommand]
    private async Task CargarEmpaquesAsync()
    {
        await EjecutarSeguroAsync(CargarEmpaquesSeguroAsync);
    }

    private async Task CargarEmpaquesSeguroAsync()
    {
        Empaques = servicioEmpaques.Listar();
    }

    /// <summary>Tap en una tarjeta: abre la edición de ese empaque.</summary>
    [RelayCommand]
    private async Task AbrirEmpaqueAsync(Empaque empaque)
    {
        if (empaque == null)
            return;

        await Shell.Current.GoToAsync($"empaques/editar?id={empaque.Id}");
    }

    /// <summary>Botón "+ Nuevo empaque": abre el formulario vacío.</summary>
    [RelayCommand]
    private async Task NuevoEmpaqueAsync()
    {
        await Shell.Current.GoToAsync("empaques/editar");
    }
}

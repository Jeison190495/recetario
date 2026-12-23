using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Recetario.App.Servicios;
using Recetario.Core;

namespace Recetario.App.ViewModels;

/// <summary>
/// Lista de ingredientes con búsqueda por nombre. Mismo patrón que
/// ListaRecetasViewModel: SearchBar dispara el comando de carga,
/// tap en la tarjeta abre la edición, botón inferior crea uno nuevo.
/// </summary>
public partial class IngredientesViewModel : ViewModelBase
{
    private readonly ServicioIngredientes servicioIngredientes;

    [ObservableProperty]
    private string textoBusqueda = string.Empty;

    [ObservableProperty]
    private List<Ingrediente> ingredientes = [];

    [ObservableProperty]
    private string mensajeVacio = "No hay ingredientes todavía.\n¡Agrega el primero con el botón de abajo!";

    public IngredientesViewModel(ServicioIngredientes servicioIngredientes)
    {
        this.servicioIngredientes = servicioIngredientes;
    }

    /// <summary>Carga la lista (con el filtro de búsqueda si hay texto).</summary>
    [RelayCommand]
    private async Task CargarIngredientesAsync()
    {
        await EjecutarSeguroAsync(CargarIngredientesSeguroAsync);
    }

    private async Task CargarIngredientesSeguroAsync()
    {
        Ingredientes = servicioIngredientes.Listar(TextoBusqueda);

        if (Ingredientes.Count == 0 && !string.IsNullOrWhiteSpace(TextoBusqueda))
            MensajeVacio = $"No se encontraron ingredientes para \"{TextoBusqueda}\".";
        else if (Ingredientes.Count == 0)
            MensajeVacio = "No hay ingredientes todavía.\n¡Agrega el primero con el botón de abajo!";
    }

    /// <summary>Tap en una tarjeta: abre la edición de ese ingrediente.</summary>
    [RelayCommand]
    private async Task AbrirIngredienteAsync(Ingrediente ingrediente)
    {
        if (ingrediente == null)
            return;

        await Shell.Current.GoToAsync($"ingredientes/editar?id={ingrediente.Id}");
    }

    /// <summary>Botón "+ Nuevo ingrediente": abre el formulario vacío.</summary>
    [RelayCommand]
    private async Task NuevoIngredienteAsync()
    {
        await Shell.Current.GoToAsync("ingredientes/editar");
    }

    /// <summary>Botón "🌐 Buscar precios en internet": abre la pantalla de aprobación.</summary>
    [RelayCommand]
    private async Task BuscarPreciosAsync()
    {
        await Shell.Current.GoToAsync("precios-internet");
    }
}

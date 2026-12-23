using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Recetario.App.Servicios;

namespace Recetario.App.ViewModels;

/// <summary>
/// Pantalla de fuentes: muestra todas las fuentes registradas en la BD
/// (agrupadas por nombre) y permite abrir el wizard de receta prellenado
/// con una de ellas ("Crear receta con esta fuente").
/// </summary>
public partial class FuentesViewModel : ViewModelBase
{
    private readonly ServicioRecetas servicioRecetas;

    [ObservableProperty]
    private List<FuenteResumen> fuentes = [];

    [ObservableProperty]
    private string mensajeVacio = string.Empty;

    public FuentesViewModel(ServicioRecetas servicioRecetas)
    {
        this.servicioRecetas = servicioRecetas;
    }

    [RelayCommand]
    private async Task CargarFuentesAsync()
    {
        await EjecutarSeguroAsync(CargarFuentesSeguroAsync);
    }

    private async Task CargarFuentesSeguroAsync()
    {
        Fuentes = servicioRecetas.ListarFuentes();

        MensajeVacio = Fuentes.Count == 0
            ? "Aún no hay fuentes. Se crean automáticamente cuando agregas una fuente a una receta."
            : string.Empty;
    }

    /// <summary>Tap en "Crear receta con esta fuente": abre el wizard prellenado.</summary>
    [RelayCommand]
    private async Task CrearRecetaConFuenteAsync(FuenteResumen fuente)
    {
        await EjecutarSeguroAsync(() => CrearRecetaConFuenteSeguroAsync(fuente));
    }

    private async Task CrearRecetaConFuenteSeguroAsync(FuenteResumen fuente)
    {
        if (fuente == null)
            return;

        // El wizard recibe el nombre de la fuente por query y la preselecciona.
        await Shell.Current.GoToAsync($"recetas/editar?fuente={Uri.EscapeDataString(fuente.Nombre)}");
    }

    /// <summary>
    /// Tap en la tarjeta de una fuente: abre "Mis recetas" filtrado por esa fuente.
    /// </summary>
    [RelayCommand]
    private async Task VerRecetasDeFuenteAsync(FuenteResumen fuente)
    {
        await EjecutarSeguroAsync(() => VerRecetasDeFuenteSeguroAsync(fuente));
    }

    private async Task VerRecetasDeFuenteSeguroAsync(FuenteResumen fuente)
    {
        if (fuente == null)
            return;

        // La lista de recetas recibe el filtro por query (?fuente=Nombre).
        await Shell.Current.GoToAsync($"///MainPage?fuente={Uri.EscapeDataString(fuente.Nombre)}");
    }
}

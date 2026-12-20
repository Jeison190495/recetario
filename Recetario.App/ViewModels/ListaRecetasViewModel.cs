using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Recetario.App.Servicios;
using Recetario.Core;

namespace Recetario.App.ViewModels;

/// <summary>
/// Pantalla principal: lista de recetas con búsqueda por nombre.
/// Los comandos (lo que ejecutan los botones) los escribe Jeison.
/// </summary>
public partial class ListaRecetasViewModel : ViewModelBase
{
    private readonly ServicioRecetas servicioRecetas;

    // ============================================================
    // PROPIEDADES QUE LA PANTALLA MUESTRA (ya enlazadas en el XAML)
    // ============================================================

    /// <summary>Lo que escribe el usuario en la barra de búsqueda.</summary>
    [ObservableProperty]
    private string textoBusqueda = string.Empty;

    /// <summary>La lista de recetas que muestra el CollectionView.</summary>
    [ObservableProperty]
    private List<Receta> recetas = [];

    /// <summary>Mensaje para estados vacíos ("no hay recetas", "sin resultados").</summary>
    [ObservableProperty]
    private string mensajeVacio = "Aún no hay recetas. ¡Crea la primera!";

    public ListaRecetasViewModel(ServicioRecetas servicioRecetas)
    {
        this.servicioRecetas = servicioRecetas;
    }

    // ============================================================
    // COMANDOS (los botones llaman a estos)
    // ============================================================

    /// <summary>
    /// Se ejecuta al entrar a la pantalla y al confirmar la búsqueda.
    /// Debe: llamar a servicioRecetas.ListarRecetas(TextoBusqueda),
    /// asignar el resultado a Recetas y ajustar MensajeVacio si la lista queda vacía.
    /// </summary>
    [RelayCommand]
    private async Task CargarRecetasAsync()
    {
        await EjecutarSeguroAsync(CargarRecetasSeguroAsync);
    }
    private async Task CargarRecetasSeguroAsync()
    {
        // TODO(Jeison): implementar.
        // 1. Pide a servicioRecetas la lista de recetas filtrada por TextoBusqueda.
        // 2. Asigna el resultado a la propiedad Recetas.
        Recetas = servicioRecetas.ListarRecetas(TextoBusqueda);
        // 3. Si la lista quedó vacía, ajusta MensajeVacio:
        //    - si TextoBusqueda está vacío → "Aún no hay recetas. ¡Crea la primera!"
        //    - si había texto de búsqueda → "No hay recetas que coincidan con la búsqueda."
        //    - si hay resultados → MensajeVacio = string.Empty
        // (es async Task porque más adelante la BD podría cargarse en segundo plano)
        if (Recetas.Count == 0)
        {
            MensajeVacio = string.IsNullOrWhiteSpace(TextoBusqueda)
                ? "Aún no hay recetas. ¡Crea la primera!"
                : "No hay recetas que coincidan con la búsqueda.";
        }
        else
        {
            MensajeVacio = string.Empty;
        }
    }

    /// <summary>
    /// Se ejecuta al tocar una receta de la lista (tap en el CollectionView).
    /// Debe: navegar a la pantalla de detalle pasando el Id de la receta.
    /// </summary>
    [RelayCommand]
    private async Task AbrirRecetaAsync(Receta receta)
    {
        // TODO(Jeison): implementar.
        // Navega a la ruta "recetas/detalle" pasando el Id de la receta como parámetro
        // de query (la ruta ya está registrada en AppShell):
        await Shell.Current.GoToAsync($"recetas/detalle?id={receta.Id}");

    }

    /// <summary>
    /// Se ejecuta al tocar el botón "+" (nueva receta).
    /// Debe: navegar a la pantalla de edición SIN id (receta nueva).
    /// </summary>
    [RelayCommand]
    private async Task NuevaRecetaAsync()
    {
        // TODO(Jeison): implementar.
        // Navega a la ruta "recetas/editar" SIN parámetro (receta nueva):
        await Shell.Current.GoToAsync("recetas/editar");
    }
}

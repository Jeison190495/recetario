using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Recetario.App.Servicios;
using Recetario.Core;

namespace Recetario.App.ViewModels;

/// <summary>
/// Pantalla principal: lista de recetas con búsqueda por nombre y filtros
/// por fuente, categoría y dificultad.
/// Puede llegar con un filtro de fuente por query (?fuente=Nombre) desde
/// la pantalla de Fuentes: muestra solo las recetas de esa fuente.
/// </summary>
[QueryProperty(nameof(FuenteFiltro), "fuente")]
public partial class ListaRecetasViewModel : ViewModelBase
{
    private readonly ServicioRecetas servicioRecetas;
    private readonly ServicioCatalogos servicioCatalogos;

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

    /// <summary>
    /// Nombre de la fuente con la que se filtró (llega por query desde Fuentes).
    /// Vacío = sin filtro (se muestran todas las recetas).
    /// </summary>
    [ObservableProperty]
    private string? fuenteFiltro;

    /// <summary>Catálogos para los pickers de filtro (primera opción = "Todas").</summary>
    [ObservableProperty]
    private List<string> nombresFuentes = [];

    [ObservableProperty]
    private List<string> nombresCategorias = [];

    [ObservableProperty]
    private List<string> nombresDificultades = [];

    /// <summary>Índice seleccionado en cada picker (0 = "Todas").</summary>
    [ObservableProperty]
    private int indiceFuente;

    [ObservableProperty]
    private int indiceCategoria;

    [ObservableProperty]
    private int indiceDificultad;

    /// <summary>Fuente elegida en el picker (null = todas). Se resuelve por nombre.</summary>
    public string? FuenteSeleccionada => IndiceFuente > 0 ? NombresFuentes[IndiceFuente] : null;

    /// <summary>Id de la categoría elegida (null = todas). El catálogo va desplazado 1 por "Todas".</summary>
    public int? CategoriaSeleccionadaId => IndiceCategoria > 0 ? categorias[IndiceCategoria - 1].Id : null;

    /// <summary>Id de la dificultad elegida (null = todas). El catálogo va desplazado 1 por "Todas".</summary>
    public int? DificultadSeleccionadaId => IndiceDificultad > 0 ? dificultades[IndiceDificultad - 1].Id : null;

    private List<Categoria> categorias = [];
    private List<Dificultad> dificultades = [];

    /// <summary>Texto del chip "Filtrando por: X ✕" (vacío = no se muestra).</summary>
    public string TextoFiltroFuente => string.IsNullOrWhiteSpace(FuenteFiltro)
        ? string.Empty
        : $"📚 Filtrando por fuente: {FuenteFiltro}";

    /// <summary>¿Hay filtro de fuente activo? (para mostrar/ocultar el chip).</summary>
    public bool TieneFiltroFuente => !string.IsNullOrWhiteSpace(FuenteFiltro);

    /// <summary>Cuando cambia el filtro, el chip y el título se repintan (son calculados).</summary>
    partial void OnFuenteFiltroChanged(string? value)
    {
        OnPropertyChanged(nameof(TextoFiltroFuente));
        OnPropertyChanged(nameof(TieneFiltroFuente));
        // Sincroniza el picker de fuente con el chip (si el catálogo ya cargó).
        if (!string.IsNullOrWhiteSpace(value) && NombresFuentes.Contains(value))
        {
            IndiceFuente = NombresFuentes.IndexOf(value);
        }
    }

    public ListaRecetasViewModel(ServicioRecetas servicioRecetas, ServicioCatalogos servicioCatalogos)
    {
        this.servicioRecetas = servicioRecetas;
        this.servicioCatalogos = servicioCatalogos;
        // Los pickers de filtro necesitan los catálogos desde que la página aparece
        // (el QueryProperty solo dispara carga cuando hay id en la query).
        _ = CargarCatalogosSeguroAsync();
    }

    /// <summary>Carga fuentes/categorías/dificultades para los pickers de filtro.</summary>
    private async Task CargarCatalogosSeguroAsync()
    {
        await EjecutarSeguroAsync(() =>
        {
            List<string> fuentes = servicioRecetas.ListarFuentes().Select(f => f.Nombre).ToList();
            categorias = servicioCatalogos.ListarCategorias();
            dificultades = servicioCatalogos.ListarDificultades();

            // Primera opción "Todas" en cada picker (índice 0 = sin filtro).
            NombresFuentes = ["Todas", .. fuentes];
            NombresCategorias = ["Todas", .. categorias.Select(c => c.Nombre)];
            NombresDificultades = ["Todas", .. dificultades.Select(d => d.Nombre)];
            return Task.CompletedTask;
        });
    }

    /// <summary>Cambió un picker de filtro → recarga la lista con los filtros activos.</summary>
    partial void OnIndiceFuenteChanged(int value) => _ = CargarRecetasAsync();
    partial void OnIndiceCategoriaChanged(int value) => _ = CargarRecetasAsync();
    partial void OnIndiceDificultadChanged(int value) => _ = CargarRecetasAsync();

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
        // 1. Pide a servicioRecetas la lista de recetas filtrada por TextoBusqueda
        //    y por la fuente del filtro (si llegó uno por query).
        // 2. Asigna el resultado a la propiedad Recetas.
        // El picker de fuente manda cuando está activo; si no, se respeta el chip (query).
        string? fuenteEfectiva = FuenteSeleccionada ?? FuenteFiltro;
        Recetas = servicioRecetas.ListarRecetas(TextoBusqueda, fuenteEfectiva, CategoriaSeleccionadaId, DificultadSeleccionadaId);
        // 3. Si la lista quedó vacía, ajusta MensajeVacio:
        //    - si TextoBusqueda está vacío → "Aún no hay recetas. ¡Crea la primera!"
        //    - si había texto de búsqueda → "No hay recetas que coincidan con la búsqueda."
        //    - si hay resultados → MensajeVacio = string.Empty
        // (es async Task porque más adelante la BD podría cargarse en segundo plano)
        if (Recetas.Count == 0)
        {
            MensajeVacio = !string.IsNullOrWhiteSpace(TextoBusqueda)
                ? "No hay recetas que coincidan con la búsqueda."
                : (IndiceFuente > 0 || IndiceCategoria > 0 || IndiceDificultad > 0 || !string.IsNullOrWhiteSpace(FuenteFiltro))
                    ? "No hay recetas con esos filtros."
                    : "Aún no hay recetas. ¡Crea la primera!";
        }
        else
        {
            MensajeVacio = string.Empty;
        }
    }

    /// <summary>Tap en "✕" del chip de filtro: quita el filtro de fuente y recarga.</summary>
    [RelayCommand]
    private async Task QuitarFiltroFuenteAsync()
    {
        FuenteFiltro = null;
        TextoBusqueda = string.Empty;
        await CargarRecetasAsync();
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

using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Recetario.App.Servicios;
using Recetario.Core;

namespace Recetario.App.ViewModels;

/// <summary>
/// Formulario para crear o editar una receta (cabecera: nombre, descripción,
/// peso, categoría, dificultad, empaque). Los ingredientes y pasos se gestionan
/// desde el detalle, por ahora este formulario solo maneja la cabecera.
/// </summary>
[QueryProperty(nameof(RecetaId), "id")]
public partial class EditarRecetaViewModel : ViewModelBase
{
    private readonly ServicioRecetas servicioRecetas;
    private readonly ServicioCatalogos servicioCatalogos;

    // ============================================================
    // PROPIEDADES QUE LA PANTALLA MUESTRA
    // ============================================================

    [ObservableProperty]
    private int recetaId;

    /// <summary>Null = receta nueva; con valor = edición.</summary>
    [ObservableProperty]
    private Receta? receta;

    [ObservableProperty]
    private string tituloPantalla = "Nueva receta";

    [ObservableProperty]
    private string nombre = string.Empty;

    [ObservableProperty]
    private string descripcion = string.Empty;

    [ObservableProperty]
    private string pesoProducto = string.Empty;

    // Catálogos para los Pickers
    [ObservableProperty]
    private List<Categoria> categorias = [];

    [ObservableProperty]
    private List<Dificultad> dificultades = [];

    [ObservableProperty]
    private List<Empaque> empaques = [];

    // Selecciones del usuario (dos-way binding con los Pickers)
    [ObservableProperty]
    private Categoria? categoriaSeleccionada;

    [ObservableProperty]
    private Dificultad? dificultadSeleccionada;

    [ObservableProperty]
    private Empaque? empaqueSeleccionado;

    public EditarRecetaViewModel(ServicioRecetas servicioRecetas, ServicioCatalogos servicioCatalogos)
    {
        this.servicioRecetas = servicioRecetas;
        this.servicioCatalogos = servicioCatalogos;

        // OJO: CargarDatos solo se dispara cuando llega el "id" por navegación
        // (QueryProperty). Al crear una receta NUEVA no llega ningún id,
        // así que sin esto los Pickers quedarían vacíos.
        Categorias = servicioCatalogos.ListarCategorias();
        Dificultades = servicioCatalogos.ListarDificultades();
        Empaques = servicioCatalogos.ListarEmpaques();
    }

    partial void OnRecetaIdChanged(int value)
    {
        CargarDatosCommand.Execute(null);
    }

    // ============================================================
    // COMANDOS
    // ============================================================

    /// <summary>
    /// Carga los catálogos (siempre) y, si RecetaId > 0, los datos de la receta a editar.
    /// </summary>
    [RelayCommand]
    private async Task CargarDatosAsync()
    {
        // TODO(Jeison): implementar.
        // 1. Cargar los catálogos UNA vez:
        Categorias = servicioCatalogos.ListarCategorias();
        Dificultades = servicioCatalogos.ListarDificultades();
        Empaques = servicioCatalogos.ListarEmpaques();
        // 2. Si RecetaId > 0 (edición):
        Receta? receta = servicioRecetas.ObtenerPorId(RecetaId);
        if (receta != null)
        {
            Receta = receta;
            TituloPantalla = "Editar receta";
            Nombre = receta.Nombre ?? string.Empty;
            Descripcion = receta.Descripcion ?? string.Empty;
            PesoProducto = receta.PesoProducto.ToString();
            CategoriaSeleccionada = receta.Categoria;
            DificultadSeleccionada = receta.Dificultad;
            EmpaqueSeleccionado = receta.Empaque;
        }


        // 3. Si RecetaId == 0 → es nueva, no se carga nada más.
        if (RecetaId == 0)
        {
            Receta = null;
            TituloPantalla = "Nueva receta";
            Nombre = string.Empty; Descripcion = string.Empty; PesoProducto = string.Empty;
            CategoriaSeleccionada = null;
            DificultadSeleccionada = null;
            EmpaqueSeleccionado = null;
        }
    }

    /// <summary>
    /// Botón "Guardar": arma la entidad Receta con lo del formulario,
    /// llama al servicio (Crear o Editar según RecetaId) y vuelve atrás si salió bien.
    /// </summary>
    [RelayCommand]
    private async Task GuardarAsync()
    {
        await EjecutarSeguroAsync(GuardarInternoAsync);
    }

    private async Task GuardarInternoAsync()
    {

        List<string> errores = new List<string>();
        if (Nombre.Length > 100)
        {
            errores.Add("El nombre no puede superar los 100 caracteres.");
        }
        if (string.IsNullOrWhiteSpace(Nombre))
        {
            errores.Add("El nombre es obligatorio.");
        }

        if (Descripcion.Length > 500)
        {
            errores.Add("La descripción no puede superar los 500 caracteres.");
        }
        // El peso se intenta parsear 2 veces:
        // 1. Con la cultura del dispositivo (en español acepta "1,5").
        // 2. Si falla, con cultura invariante (acepta "1.5" con punto decimal).
        // Así el usuario puede escribir con coma o punto y siempre sale el mismo número.
        if (!decimal.TryParse(PesoProducto, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal peso))
        {
            if (!decimal.TryParse(PesoProducto, NumberStyles.Number, CultureInfo.InvariantCulture, out peso))
            {
                errores.Add("El peso del producto debe ser un número válido.");
            }
        }

        if (CategoriaSeleccionada == null)
        {
            errores.Add("Debe seleccionar una categoría.");
        }
        if (DificultadSeleccionada == null)
        {
            errores.Add("Debe seleccionar una dificultad.");
        }

        if (errores.Count > 0)
        {
            await Shell.Current.DisplayAlertAsync("Errores", string.Join("\n", errores), "OK");
            return;
        }


        // TODO(Jeison): implementar.
        // 1. Armar la entidad:
        Receta receta = Receta ?? new Receta();
        receta.Nombre = Nombre.Trim();
        receta.Descripcion = string.IsNullOrWhiteSpace(Descripcion) ? null : Descripcion.Trim();
        receta.PesoProducto = peso;
        receta.CategoriaId = CategoriaSeleccionada?.Id ?? 0;
        receta.DificultadId = DificultadSeleccionada?.Id ?? 0;
        receta.EmpaqueId = EmpaqueSeleccionado?.Id;   // null = sin empaque
                                                      // 2. Decidir según RecetaId:
        ResultadoOperacion resultado = RecetaId > 0
            ? servicioRecetas.Editar(receta)
            : servicioRecetas.Crear(receta);
        // 3. Si resultado.Exito → await Shell.Current.GoToAsync("..");
        //    Si no → DisplayAlert("Errores", string.Join("\n", resultado.Errores), "OK");
        if (resultado.Exito)
        {
            await Shell.Current.GoToAsync("..");
        }
        else
        {
            await Shell.Current.DisplayAlertAsync("Errores", string.Join("\n", resultado.Errores), "OK");
        }
    }

    /// <summary>Botón "Cancelar": vuelve atrás sin guardar.</summary>
    [RelayCommand]
    private async Task CancelarAsync()
    {
        // TODO(Jeison): implementar.
        await Shell.Current.GoToAsync("..");
    }
}

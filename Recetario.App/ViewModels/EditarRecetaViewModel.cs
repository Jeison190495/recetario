using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Recetario.App.Servicios;
using Recetario.Core;

namespace Recetario.App.ViewModels;

/// <summary>
/// Wizard de receta en una sola pantalla con secciones desplegables (Expander):
/// 1) Detalles (nombre, descripción, peso, categoría, dificultad, empaque)
/// 2) Fuente (dropdown con fuentes existentes o crear una nueva)
/// 3) Ingredientes (tabla: ingrediente | cantidad | unidad)
/// 4) Pasos
/// Guardado progresivo: los detalles se guardan primero (crea la receta si es
/// nueva) y las demás secciones se habilitan sobre esa receta ya guardada.
/// </summary>
[QueryProperty(nameof(RecetaId), "id")]
[QueryProperty(nameof(FuentePreseleccionada), "fuente")]
public partial class EditarRecetaViewModel : ViewModelBase
{
    private readonly ServicioRecetas servicioRecetas;
    private readonly ServicioCatalogos servicioCatalogos;
    private readonly ServicioIngredientes servicioIngredientes;

    // ============================================================
    // NAVEGACIÓN
    // ============================================================

    [ObservableProperty]
    private int recetaId;

    /// <summary>Nombre de fuente que llega desde FuentesPage (?fuente=Nombre).</summary>
    [ObservableProperty]
    private string? fuentePreseleccionada;

    /// <summary>Null = receta nueva; con valor = edición.</summary>
    [ObservableProperty]
    private Receta? receta;

    [ObservableProperty]
    private string tituloPantalla = "Nueva receta";

    /// <summary>¿La receta ya está guardada? Habilita las secciones 2-4.</summary>
    public bool RecetaGuardada => RecetaId > 0;

    /// <summary>Aviso que ve el usuario según el estado.</summary>
    public string AvisoRecetaGuardada => RecetaGuardada
        ? "✅ Receta guardada. Ya puedes agregar fuente, ingredientes y pasos."
        : "Guarda primero los detalles para habilitar fuente, ingredientes y pasos.";

    /// <summary>Controla si la sección de fuente está abierta (colapsable).</summary>
    [ObservableProperty]
    private bool seccionFuenteAbierta;

    /// <summary>Controla si la sección de ingredientes está abierta.</summary>
    [ObservableProperty]
    private bool seccionIngredientesAbierta;

    /// <summary>Controla si la sección de pasos está abierta.</summary>
    [ObservableProperty]
    private bool seccionPasosAbierta;

    // ============================================================
    // SECCIÓN 1: DETALLES
    // ============================================================

    [ObservableProperty]
    private string nombre = string.Empty;

    [ObservableProperty]
    private string descripcion = string.Empty;

    [ObservableProperty]
    private string pesoProducto = string.Empty;

    [ObservableProperty]
    private List<Categoria> categorias = [];

    [ObservableProperty]
    private List<Dificultad> dificultades = [];

    [ObservableProperty]
    private List<Empaque> empaques = [];

    [ObservableProperty]
    private Categoria? categoriaSeleccionada;

    [ObservableProperty]
    private Dificultad? dificultadSeleccionada;

    [ObservableProperty]
    private Empaque? empaqueSeleccionado;

    // ============================================================
    // SECCIÓN 2: FUENTE
    // ============================================================

    /// <summary>Nombres de fuentes ya registradas en la BD (para el dropdown).</summary>
    [ObservableProperty]
    private List<string> fuentesExistentes = [];

    /// <summary>Fuente elegida en el dropdown (null = crear una nueva).</summary>
    [ObservableProperty]
    private string? fuenteSeleccionada;

    /// <summary>true = mostrar el formulario de fuente nueva; false = usar el dropdown.</summary>
    [ObservableProperty]
    private bool mostrarNuevaFuente;

    [ObservableProperty]
    private string nombreNuevaFuente = string.Empty;

    public List<string> TiposOrigen { get; } = ["Libro", "Internet", "Propia", "Regalo"];

    [ObservableProperty]
    private string? tipoOrigenSeleccionado;

    [ObservableProperty]
    private string? urlNuevaFuente;

    /// <summary>
    /// Fuente activa de la receta: la sección 3 muestra SOLO sus ingredientes.
    /// null = fuente nueva aún sin guardar (lista en blanco) o receta sin fuentes.
    /// </summary>
    [ObservableProperty]
    private Fuente? fuenteActiva;

    /// <summary>true cuando la sección 3 debe avisar "fuente nueva, lista en blanco".</summary>
    public bool MostrarAvisoFuenteNueva => FuenteActiva == null;

    partial void OnFuenteActivaChanged(Fuente? value)
    {
        OnPropertyChanged(nameof(MostrarAvisoFuenteNueva));
    }

    // ============================================================
    // SECCIÓN 3: INGREDIENTES
    // ============================================================

    [ObservableProperty]
    private List<Ingrediente> ingredientesCatalogo = [];

    [ObservableProperty]
    private List<Unidad> unidades = [];

    [ObservableProperty]
    private Ingrediente? ingredienteSeleccionado;

    [ObservableProperty]
    private string cantidad = string.Empty;

    [ObservableProperty]
    private Unidad? unidadSeleccionada;

    // ============================================================
    // SECCIÓN 4: PASOS
    // ============================================================

    [ObservableProperty]
    private string nuevoPaso = string.Empty;

    public EditarRecetaViewModel(
        ServicioRecetas servicioRecetas,
        ServicioCatalogos servicioCatalogos,
        ServicioIngredientes servicioIngredientes)
    {
        this.servicioRecetas = servicioRecetas;
        this.servicioCatalogos = servicioCatalogos;
        this.servicioIngredientes = servicioIngredientes;

        // Catálogos en el constructor: QueryProperty no dispara la carga para
        // rutas sin id (receta nueva), así que los Pickers quedarían vacíos.
        CargarCatalogos();
    }

    /// <summary>Al llegar el id por navegación, carga la receta.</summary>
    partial void OnRecetaIdChanged(int value)
    {
        OnPropertyChanged(nameof(RecetaGuardada));
        OnPropertyChanged(nameof(AvisoRecetaGuardada));
        CargarDatosCommand.Execute(null);
    }

    /// <summary>Si llega ?fuente=Nombre desde FuentesPage, preselecciona el dropdown.</summary>
    partial void OnFuentePreseleccionadaChanged(string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            FuenteSeleccionada = value;
            MostrarNuevaFuente = false;
        }
    }

    partial void OnFuenteSeleccionadaChanged(string? value)
    {
        // Cambiar la fuente del dropdown cambia la fuente activa: la sección 3
        // carga los ingredientes de esa fuente (o queda en blanco si la receta
        // aún no la tiene guardada).
        ActualizarFuenteActiva();
    }

    partial void OnMostrarNuevaFuenteChanged(bool value)
    {
        // "Usar una fuente nueva": la sección 3 arranca en blanco (la fuente
        // todavía no existe para esta receta).
        ActualizarFuenteActiva();
    }

    /// <summary>
    /// Sincroniza FuenteActiva con la fuente elegida en la sección 2:
    /// si la receta ya la tiene guardada, carga sus ingredientes; si no,
    /// queda null (lista en blanco hasta guardarla).
    /// </summary>
    private void ActualizarFuenteActiva()
    {
        if (RecetaId == 0)
        {
            FuenteActiva = null;
            return;
        }

        string nombreActivo = MostrarNuevaFuente ? NombreNuevaFuente : (FuenteSeleccionada ?? string.Empty);
        if (string.IsNullOrWhiteSpace(nombreActivo))
        {
            FuenteActiva = null;
            return;
        }

        Receta? receta = servicioRecetas.ObtenerPorId(RecetaId);
        FuenteActiva = receta?.Fuentes.FirstOrDefault(f => f.Nombre == nombreActivo);
    }

    /// <summary>Carga los catálogos para los Pickers.</summary>
    private void CargarCatalogos()
    {
        Categorias = servicioCatalogos.ListarCategorias();
        Dificultades = servicioCatalogos.ListarDificultades();
        Empaques = servicioCatalogos.ListarEmpaques();
        IngredientesCatalogo = servicioIngredientes.Listar();
        Unidades = servicioCatalogos.ListarUnidades();
        FuentesExistentes = servicioRecetas.ListarFuentes().Select(f => f.Nombre).ToList();
    }

    [RelayCommand]
    private async Task CargarDatosAsync()
    {
        await EjecutarSeguroAsync(CargarDatosSeguroAsync);
    }

    private async Task CargarDatosSeguroAsync()
    {
        CargarCatalogos();

        if (RecetaId > 0)
        {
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

                // Si la receta ya tiene fuente, preselecciona la primera SOLO si
                // el usuario no acaba de elegir otra (al agregar un ingrediente
                // se recarga todo y resetear el picker hacía que la sección 3
                // saltara a otra fuente → parecía que no se guardaba).
                Fuente? primeraFuente = receta.Fuentes.FirstOrDefault();
                if (primeraFuente != null && string.IsNullOrWhiteSpace(FuenteSeleccionada))
                {
                    FuenteSeleccionada = primeraFuente.Nombre;
                    MostrarNuevaFuente = false;
                }

                // Sincroniza la fuente activa con lo cargado (la sección 3
                // muestra solo sus ingredientes).
                ActualizarFuenteActiva();
            }
        }
        else
        {
            Receta = null;
            TituloPantalla = "Nueva receta";
        }
    }

    // ============================================================
    // SECCIÓN 1: GUARDAR DETALLES
    // ============================================================

    /// <summary>
    /// Botón "Guardar detalles": valida y crea/edita la cabecera. Si es nueva,
    /// la receta queda creada en BD y se abre la sección de fuente.
    /// </summary>
    [RelayCommand]
    private async Task GuardarDetallesAsync()
    {
        await EjecutarSeguroAsync(GuardarDetallesSeguroAsync);
    }

    private async Task GuardarDetallesSeguroAsync()
    {
        List<string> errores = new List<string>();

        if (string.IsNullOrWhiteSpace(Nombre))
            errores.Add("El nombre es obligatorio.");
        else if (Nombre.Length > 100)
            errores.Add("El nombre no puede superar los 100 caracteres.");

        if (Descripcion.Length > 500)
            errores.Add("La descripción no puede superar los 500 caracteres.");

        if (!TryParseDecimal(PesoProducto, out decimal peso) || peso <= 0)
            errores.Add("El peso del producto debe ser un número mayor que cero.");

        if (CategoriaSeleccionada == null)
            errores.Add("Debe seleccionar una categoría.");
        if (DificultadSeleccionada == null)
            errores.Add("Debe seleccionar una dificultad.");

        if (errores.Count > 0)
        {
            await Shell.Current.DisplayAlertAsync("Errores", string.Join("\n", errores), "OK");
            return;
        }

        Receta receta = Receta ?? new Receta();
        receta.Nombre = Nombre.Trim();
        receta.Descripcion = string.IsNullOrWhiteSpace(Descripcion) ? null : Descripcion.Trim();
        receta.PesoProducto = peso;
        receta.CategoriaId = CategoriaSeleccionada?.Id ?? 0;
        receta.DificultadId = DificultadSeleccionada?.Id ?? 0;
        receta.EmpaqueId = EmpaqueSeleccionado?.Id;   // null = sin empaque

        ResultadoOperacion resultado = RecetaId > 0
            ? servicioRecetas.Editar(receta)
            : servicioRecetas.Crear(receta);

        if (!resultado.Exito)
        {
            await Shell.Current.DisplayAlertAsync("Errores", string.Join("\n", resultado.Errores), "OK");
            return;
        }

        // Si era nueva: EF ya rellenó receta.Id al hacer SaveChanges dentro de Crear.
        if (RecetaId == 0)
        {
            RecetaId = receta.Id;   // dispara OnRecetaIdChanged → recarga todo
            TituloPantalla = "Editar receta";
            SeccionFuenteAbierta = true;   // abre la sección de fuente
        }

        await Shell.Current.DisplayAlertAsync(
            "Detalles guardados",
            "Ahora puedes agregar la fuente, los ingredientes y los pasos.",
            "Continuar");
    }

    /// <summary>Botón "Cancelar": vuelve atrás sin guardar.</summary>
    [RelayCommand]
    private async Task CancelarAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    /// <summary>
    /// Botón "Guardar receta" (visible siempre): guarda los detalles si hay
    /// cambios pendientes y confirma al usuario que TODO quedó guardado.
    /// Así el usuario sabe que no pierde lo que escribió al salir.
    /// </summary>
    [RelayCommand]
    private async Task GuardarRecetaAsync()
    {
        await EjecutarSeguroAsync(GuardarRecetaSeguroAsync);
    }

    private async Task GuardarRecetaSeguroAsync()
    {
        // Receta nueva: los detalles son obligatorios (crean la receta).
        if (RecetaId == 0)
        {
            await GuardarDetallesSeguroAsync();
            return;
        }

        // Receta ya creada: re-guarda los detalles por si el usuario cambió
        // algo (nombre, peso, empaque...). Fuente, ingredientes y pasos ya
        // quedaron guardados en su momento (guardado progresivo).
        await GuardarDetallesSeguroAsync();
    }

    // ============================================================
    // COLAPSAR/EXPANDIR SECCIONES (paneles desplegables)
    // ============================================================

    /// <summary>Tap en el encabezado de la sección 2: abre/cierra.</summary>
    [RelayCommand]
    private void AlternarSeccionFuente()
    {
        SeccionFuenteAbierta = !SeccionFuenteAbierta;
    }

    /// <summary>Tap en el encabezado de la sección 3: abre/cierra.</summary>
    [RelayCommand]
    private void AlternarSeccionIngredientes()
    {
        SeccionIngredientesAbierta = !SeccionIngredientesAbierta;
    }

    /// <summary>Tap en el encabezado de la sección 4: abre/cierra.</summary>
    [RelayCommand]
    private void AlternarSeccionPasos()
    {
        SeccionPasosAbierta = !SeccionPasosAbierta;
    }

    // ============================================================
    // SECCIÓN 2: FUENTE
    // ============================================================

    /// <summary>Toggle "usar existente / crear nueva" desde la UI.</summary>
    [RelayCommand]
    private void AlternarFuenteNueva()
    {
        MostrarNuevaFuente = !MostrarNuevaFuente;
        if (MostrarNuevaFuente)
        {
            FuenteSeleccionada = null;
        }
    }

    /// <summary>Botón "Guardar fuente": la asocia a la receta ya guardada.</summary>
    [RelayCommand]
    private async Task GuardarFuenteAsync()
    {
        await EjecutarSeguroAsync(GuardarFuenteSeguroAsync);
    }

    private async Task GuardarFuenteSeguroAsync()
    {
        ResultadoOperacion resultado = await GuardarFuenteSiHaceFaltaAsync();
        if (!resultado.Exito)
        {
            await Shell.Current.DisplayAlertAsync("Errores", string.Join("\n", resultado.Errores), "OK");
            return;
        }

        await Shell.Current.DisplayAlertAsync("Fuente guardada", "Fuente lista. Ya puedes agregarle ingredientes.", "OK");
        await CargarDatosAsync();
    }

    /// <summary>
    /// Guarda la fuente activa si hace falta (fuente nueva escrita y aún no
    /// guardada, o fuente del dropdown que esta receta aún no tiene).
    /// </summary>
    private async Task<ResultadoOperacion> GuardarFuenteSiHaceFaltaAsync()
    {
        if (RecetaId == 0)
        {
            return ResultadoOperacion.Fallo("Guarda primero los detalles de la receta.");
        }

        string nombreActivo = MostrarNuevaFuente ? NombreNuevaFuente : (FuenteSeleccionada ?? string.Empty);

        if (string.IsNullOrWhiteSpace(nombreActivo))
        {
            return ResultadoOperacion.Fallo("Escribe el nombre de la fuente o elige una del dropdown.");
        }

        if (FuenteYaGuardadaEnReceta(nombreActivo))
        {
            return ResultadoOperacion.Ok();
        }

        ResultadoOperacion resultado;

        if (MostrarNuevaFuente)
        {
            resultado = servicioRecetas.AgregarFuente(
                RecetaId, nombreActivo, TipoOrigenSeleccionado ?? string.Empty, UrlNuevaFuente);
        }
        else
        {
            // Fuente existente en la BD: se crea una fila Fuente para esta receta
            // con el mismo nombre/tipo (el modelo no comparte filas entre recetas).
            FuenteResumen existente = servicioRecetas.ListarFuentes()
                .First(f => f.Nombre == nombreActivo);
            resultado = servicioRecetas.AgregarFuente(
                RecetaId, existente.Nombre, existente.TipoOrigen, existente.Url);
        }

        if (resultado.Exito)
        {
            // Limpia el formulario de fuente nueva y refresca el dropdown.
            NombreNuevaFuente = string.Empty;
            UrlNuevaFuente = null;
            TipoOrigenSeleccionado = null;
            FuentesExistentes = servicioRecetas.ListarFuentes().Select(f => f.Nombre).ToList();
            FuenteSeleccionada = nombreActivo;
            MostrarNuevaFuente = false;

            // La fuente recién guardada pasa a ser la activa (sección 3).
            FuenteActiva = ObtenerFuenteDeReceta();
        }

        await Task.CompletedTask;
        return resultado;
    }

    /// <summary>¿El nombre dado ya está asociado a esta receta?</summary>
    private bool FuenteYaGuardadaEnReceta(string nombreFuente)
    {
        Receta? receta = servicioRecetas.ObtenerPorId(RecetaId);
        return receta != null && receta.Fuentes.Any(f => f.Nombre == nombreFuente);
    }

    /// <summary>Busca la fila Fuente de esta receta según el nombre activo.</summary>
    private Fuente? ObtenerFuenteDeReceta()
    {
        string nombreBuscado = MostrarNuevaFuente ? NombreNuevaFuente : (FuenteSeleccionada ?? string.Empty);
        Receta? receta = servicioRecetas.ObtenerPorId(RecetaId);
        return receta?.Fuentes.FirstOrDefault(f => f.Nombre == nombreBuscado);
    }

    // ============================================================
    // SECCIÓN 3: INGREDIENTES
    // ============================================================

    /// <summary>Botón "+ Agregar ingrediente": lo agrega a la fuente activa.</summary>
    [RelayCommand]
    private async Task AgregarIngredienteAsync()
    {
        await EjecutarSeguroAsync(AgregarIngredienteSeguroAsync);
    }

    private async Task AgregarIngredienteSeguroAsync()
    {
        List<string> errores = new List<string>();

        if (IngredienteSeleccionado == null)
            errores.Add("Selecciona el ingrediente del catálogo.");
        if (!TryParseDecimal(Cantidad, out decimal cantidad) || cantidad <= 0)
            errores.Add("La cantidad debe ser un número mayor que cero.");
        if (UnidadSeleccionada == null)
            errores.Add("Selecciona la unidad (gr, ml, taza...).");

        if (errores.Count > 0)
        {
            await Shell.Current.DisplayAlertAsync("Errores", string.Join("\n", errores), "OK");
            return;
        }

        // Si la fuente aún no está guardada, la guarda ahora (flujo ágil:
        // el usuario escribe la fuente y agrega ingredientes sin pasar por "Guardar fuente").
        ResultadoOperacion resultadoFuente = await GuardarFuenteSiHaceFaltaAsync();
        if (!resultadoFuente.Exito)
        {
            await Shell.Current.DisplayAlertAsync("Errores", string.Join("\n", resultadoFuente.Errores), "OK");
            return;
        }

        Fuente? fuente = ObtenerFuenteDeReceta();
        if (fuente == null)
        {
            await Shell.Current.DisplayAlertAsync("Errores", "No se encontró la fuente de la receta.", "OK");
            return;
        }

        ResultadoOperacion resultado = servicioRecetas.AgregarIngredienteAFuente(
            fuente.Id, IngredienteSeleccionado!.Id, cantidad, UnidadSeleccionada!.Id);

        if (!resultado.Exito)
        {
            await Shell.Current.DisplayAlertAsync("Errores", string.Join("\n", resultado.Errores), "OK");
            return;
        }

        Cantidad = string.Empty;
        await CargarDatosAsync();
    }

    /// <summary>Tap en "✕" de un renglón: quita el ingrediente de la fuente.</summary>
    [RelayCommand]
    private async Task EliminarIngredienteAsync(RecetaIngrediente renglon)
    {
        await EjecutarSeguroAsync(() => EliminarIngredienteSeguroAsync(renglon));
    }

    private async Task EliminarIngredienteSeguroAsync(RecetaIngrediente renglon)
    {
        if (renglon == null)
            return;

        ResultadoOperacion resultado = servicioRecetas.EliminarIngredienteDeFuente(renglon.Id);
        if (!resultado.Exito)
        {
            await Shell.Current.DisplayAlertAsync("Error", string.Join("\n", resultado.Errores), "OK");
            return;
        }

        await CargarDatosAsync();
    }

    // ============================================================
    // SECCIÓN 4: PASOS
    // ============================================================

    /// <summary>Botón "+ Agregar paso": lo guarda al final de la lista.</summary>
    [RelayCommand]
    private async Task AgregarPasoAsync()
    {
        await EjecutarSeguroAsync(AgregarPasoSeguroAsync);
    }

    private async Task AgregarPasoSeguroAsync()
    {
        ResultadoOperacion resultado = servicioRecetas.AgregarProceso(RecetaId, NuevoPaso);
        if (!resultado.Exito)
        {
            await Shell.Current.DisplayAlertAsync("Errores", string.Join("\n", resultado.Errores), "OK");
            return;
        }

        NuevoPaso = string.Empty;
        await CargarDatosAsync();
    }

    /// <summary>Tap en "✕" de un paso: confirma y borra.</summary>
    [RelayCommand]
    private async Task EliminarPasoAsync(Proceso proceso)
    {
        await EjecutarSeguroAsync(() => EliminarPasoSeguroAsync(proceso));
    }

    private async Task EliminarPasoSeguroAsync(Proceso proceso)
    {
        if (proceso == null)
            return;

        bool confirma = await Shell.Current.DisplayAlertAsync(
            "Eliminar paso", "¿Eliminar este paso?", "Sí, eliminar", "Cancelar");

        if (!confirma)
            return;

        ResultadoOperacion resultado = servicioRecetas.EliminarProceso(proceso.Id);
        if (!resultado.Exito)
        {
            await Shell.Current.DisplayAlertAsync("Error", string.Join("\n", resultado.Errores), "OK");
            return;
        }

        await CargarDatosAsync();
    }

    /// <summary>
    /// Doble TryParse: cultura del dispositivo primero, invariante después
    /// (acepta "1,5" y "1.5").
    /// </summary>
    private static bool TryParseDecimal(string texto, out decimal valor)
    {
        valor = 0;
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        bool ok = decimal.TryParse(texto.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out valor);
        if (!ok)
            ok = decimal.TryParse(texto.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out valor);

        return ok;
    }
}

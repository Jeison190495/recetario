using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Recetario.App.Servicios;
using Recetario.Core;

namespace Recetario.App.ViewModels;

/// <summary>
/// Formulario para crear o editar un ingrediente (nombre, presentación,
/// cantidad y unidad de la presentación, precio). Mismo patrón que
/// EditarRecetaViewModel: QueryProperty "id", validaciones acumuladas
/// en una sola alerta, y guardado vía ServicioIngredientes.
/// </summary>
[QueryProperty(nameof(IngredienteId), "id")]
public partial class EditarIngredienteViewModel : ViewModelBase
{
    private readonly ServicioIngredientes servicioIngredientes;
    private readonly ServicioCatalogos servicioCatalogos;

    // ============================================================
    // PROPIEDADES QUE LA PANTALLA MUESTRA
    // ============================================================

    [ObservableProperty]
    private int ingredienteId;

    /// <summary>Null = ingrediente nuevo; con valor = edición.</summary>
    [ObservableProperty]
    private Ingrediente? ingrediente;

    [ObservableProperty]
    private string tituloPantalla = "Nuevo ingrediente";

    [ObservableProperty]
    private string nombre = string.Empty;

    [ObservableProperty]
    private string presentacion = string.Empty;

    [ObservableProperty]
    private string cantidadPresentacion = string.Empty;

    [ObservableProperty]
    private string valorPresentacion = string.Empty;

    // Catálogo de unidades para el Picker
    [ObservableProperty]
    private List<Unidad> unidades = [];

    // Selección del Picker (two-way binding)
    [ObservableProperty]
    private Unidad? unidadSeleccionada;

    public EditarIngredienteViewModel(ServicioIngredientes servicioIngredientes, ServicioCatalogos servicioCatalogos)
    {
        this.servicioIngredientes = servicioIngredientes;
        this.servicioCatalogos = servicioCatalogos;

        // OJO: CargarDatos solo se dispara cuando llega el "id" por navegación
        // (QueryProperty). Al crear un ingrediente NUEVO no llega ningún id,
        // así que sin esto el Picker de unidades quedaría vacío.
        Unidades = servicioCatalogos.ListarUnidades();
    }

    /// <summary>Cuando llega el Id por navegación, carga los datos.</summary>
    partial void OnIngredienteIdChanged(int value)
    {
        CargarDatosCommand.Execute(null);
    }

    // ============================================================
    // COMANDOS
    // ============================================================

    /// <summary>Carga el catálogo de unidades y, si hay Id, el ingrediente a editar.</summary>
    [RelayCommand]
    private async Task CargarDatosAsync()
    {
        await EjecutarSeguroAsync(CargarDatosSeguroAsync);
    }

    private async Task CargarDatosSeguroAsync()
    {
        Unidades = servicioCatalogos.ListarUnidades();

        if (IngredienteId == 0)
        {
            // Nuevo: formulario limpio.
            Ingrediente = null;
            TituloPantalla = "Nuevo ingrediente";
            Nombre = string.Empty;
            Presentacion = string.Empty;
            CantidadPresentacion = string.Empty;
            ValorPresentacion = string.Empty;
            UnidadSeleccionada = null;
            return;
        }

        Ingrediente? existente = servicioIngredientes.ObtenerPorId(IngredienteId);
        if (existente == null)
        {
            await Shell.Current.DisplayAlertAsync("Error", "El ingrediente no existe.", "OK");
            await Shell.Current.GoToAsync("..");
            return;
        }

        Ingrediente = existente;
        TituloPantalla = "Editar ingrediente";
        Nombre = existente.Nombre;
        Presentacion = existente.Presentacion;
        CantidadPresentacion = existente.CantidadPresentacion.ToString();
        ValorPresentacion = existente.ValorPresentacion.ToString();
        UnidadSeleccionada = existente.UnidadPresentacion;
    }

    /// <summary>Botón "Guardar": valida, arma la entidad y persiste.</summary>
    [RelayCommand]
    private async Task GuardarAsync()
    {
        await EjecutarSeguroAsync(GuardarSeguroAsync);
    }

    private async Task GuardarSeguroAsync()
    {
        // 1. Validaciones acumuladas (mismo estilo que EditarRecetaViewModel).
        List<string> errores = new List<string>();

        if (string.IsNullOrWhiteSpace(Nombre))
            errores.Add("El nombre del ingrediente es obligatorio.");
        else if (Nombre.Length > 100)
            errores.Add("El nombre no puede superar 100 caracteres.");

        if (string.IsNullOrWhiteSpace(Presentacion))
            errores.Add("La presentación es obligatoria (ej. 'paquete 500 g').");
        else if (Presentacion.Length > 100)
            errores.Add("La presentación no puede superar 100 caracteres.");

        // Cantidad: doble TryParse (cultura actual + invariante), igual que el peso de receta.
        if (!TryParseDecimal(CantidadPresentacion, out decimal cantidad))
        {
            errores.Add("La cantidad de la presentación debe ser un número válido.");
        }
        else if (cantidad <= 0)
        {
            errores.Add("La cantidad de la presentación debe ser mayor que cero.");
        }

        // Precio: puede ser 0 (ingrediente sin precio todavía), pero no negativo ni basura.
        if (!TryParseDecimal(ValorPresentacion, out decimal valor))
        {
            errores.Add("El precio de la presentación debe ser un número válido.");
        }
        else if (valor < 0)
        {
            errores.Add("El precio no puede ser negativo.");
        }

        if (UnidadSeleccionada == null)
            errores.Add("Debe seleccionar la unidad de la presentación.");

        if (errores.Count > 0)
        {
            await Shell.Current.DisplayAlertAsync("Errores", string.Join("\n", errores), "OK");
            return;
        }

        // 2. Armar la entidad (nueva o existente).
        Ingrediente entidad = Ingrediente ?? new Ingrediente();
        entidad.Nombre = Nombre.Trim();
        entidad.Presentacion = Presentacion.Trim();
        entidad.CantidadPresentacion = cantidad;
        entidad.ValorPresentacion = valor;
        entidad.UnidadPresentacionId = UnidadSeleccionada!.Id;

        // 3. Guardar y volver si salió bien.
        ResultadoOperacion resultado = Ingrediente == null
            ? servicioIngredientes.Crear(entidad)
            : servicioIngredientes.Editar(entidad);

        if (resultado.Exito)
        {
            await Shell.Current.GoToAsync("..");
        }
        else
        {
            await Shell.Current.DisplayAlertAsync("Errores", string.Join("\n", resultado.Errores), "OK");
        }
    }

    /// <summary>Botón "Eliminar" (solo en edición): confirma y borra.</summary>
    [RelayCommand]
    private async Task EliminarAsync()
    {
        await EjecutarSeguroAsync(EliminarSeguroAsync);
    }

    private async Task EliminarSeguroAsync()
    {
        if (Ingrediente == null)
            return;

        bool confirma = await Shell.Current.DisplayAlertAsync(
            "Eliminar ingrediente",
            "¿Seguro que quieres eliminarlo? Si lo usa alguna receta, no se podrá borrar.",
            "Sí, eliminar", "Cancelar");

        if (!confirma)
            return;

        ResultadoOperacion resultado = servicioIngredientes.Eliminar(Ingrediente.Id);
        if (resultado.Exito)
        {
            await Shell.Current.GoToAsync("..");
        }
        else
        {
            await Shell.Current.DisplayAlertAsync("Error", string.Join("\n", resultado.Errores), "OK");
        }
    }

    /// <summary>
    /// Doble TryParse: primero con la cultura del dispositivo (acepta "1,5"
    /// en es), luego con la invariante (acepta "1.5"). Igual que el peso en
    /// EditarRecetaViewModel.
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

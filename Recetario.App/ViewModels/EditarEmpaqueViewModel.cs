using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Recetario.App.Servicios;
using Recetario.Core;

namespace Recetario.App.ViewModels;

/// <summary>
/// Formulario para crear o editar un empaque (nombre, unidades que caben,
/// costo y % de manejo). Mismo patrón que EditarIngredienteViewModel:
/// QueryProperty "id", validaciones acumuladas en una sola alerta, y
/// guardado vía ServicioEmpaques.
/// </summary>
[QueryProperty(nameof(EmpaqueId), "id")]
public partial class EditarEmpaqueViewModel : ViewModelBase
{
    private readonly ServicioEmpaques servicioEmpaques;

    // ============================================================
    // PROPIEDADES QUE LA PANTALLA MUESTRA
    // ============================================================

    [ObservableProperty]
    private int empaqueId;

    /// <summary>Null = empaque nuevo; con valor = edición.</summary>
    [ObservableProperty]
    private Empaque? empaque;

    [ObservableProperty]
    private string tituloPantalla = "Nuevo empaque";

    [ObservableProperty]
    private string nombre = string.Empty;

    [ObservableProperty]
    private string unidadesPorEmpaque = string.Empty;

    [ObservableProperty]
    private string costo = string.Empty;

    [ObservableProperty]
    private string porcentajeManejo = string.Empty;

    public EditarEmpaqueViewModel(ServicioEmpaques servicioEmpaques)
    {
        this.servicioEmpaques = servicioEmpaques;
    }

    /// <summary>Cuando llega el Id por navegación, carga los datos.</summary>
    partial void OnEmpaqueIdChanged(int value)
    {
        CargarDatosCommand.Execute(null);
    }

    // ============================================================
    // COMANDOS
    // ============================================================

    /// <summary>Si hay Id, carga el empaque a editar; si no, formulario limpio.</summary>
    [RelayCommand]
    private async Task CargarDatosAsync()
    {
        await EjecutarSeguroAsync(CargarDatosSeguroAsync);
    }

    private async Task CargarDatosSeguroAsync()
    {
        if (EmpaqueId == 0)
        {
            // Nuevo: formulario limpio.
            Empaque = null;
            TituloPantalla = "Nuevo empaque";
            Nombre = string.Empty;
            UnidadesPorEmpaque = string.Empty;
            Costo = string.Empty;
            PorcentajeManejo = string.Empty;
            return;
        }

        Empaque? existente = servicioEmpaques.ObtenerPorId(EmpaqueId);
        if (existente == null)
        {
            await Shell.Current.DisplayAlertAsync("Error", "El empaque no existe.", "OK");
            await Shell.Current.GoToAsync("..");
            return;
        }

        Empaque = existente;
        TituloPantalla = "Editar empaque";
        Nombre = existente.Nombre;
        UnidadesPorEmpaque = existente.UnidadesPorEmpaque.ToString();
        Costo = existente.Costo.ToString();
        PorcentajeManejo = existente.PorcentajeManejo.ToString();
    }

    /// <summary>Botón "Guardar": valida, arma la entidad y persiste.</summary>
    [RelayCommand]
    private async Task GuardarAsync()
    {
        await EjecutarSeguroAsync(GuardarSeguroAsync);
    }

    private async Task GuardarSeguroAsync()
    {
        // 1. Validaciones acumuladas (mismo estilo que EditarIngredienteViewModel).
        List<string> errores = new List<string>();

        if (string.IsNullOrWhiteSpace(Nombre))
            errores.Add("El nombre del empaque es obligatorio.");
        else if (Nombre.Length > 100)
            errores.Add("El nombre no puede superar 100 caracteres.");

        // Unidades por empaque: entero mayor que cero.
        if (!int.TryParse(UnidadesPorEmpaque.Trim(), out int unidades) || unidades <= 0)
            errores.Add("Las unidades por empaque deben ser un número entero mayor que cero.");

        // Costo: puede ser 0 (empaque gratis/reciclado), pero no negativo ni basura.
        if (!TryParseDecimal(Costo, out decimal costo))
        {
            errores.Add("El costo del empaque debe ser un número válido.");
        }
        else if (costo < 0)
        {
            errores.Add("El costo del empaque no puede ser negativo.");
        }

        // % de manejo: puede ser 0 (sin recargo), pero no negativo ni basura.
        if (!TryParseDecimal(PorcentajeManejo, out decimal porcentaje))
        {
            errores.Add("El porcentaje de manejo debe ser un número válido.");
        }
        else if (porcentaje < 0)
        {
            errores.Add("El porcentaje de manejo no puede ser negativo.");
        }

        if (errores.Count > 0)
        {
            await Shell.Current.DisplayAlertAsync("Errores", string.Join("\n", errores), "OK");
            return;
        }

        // 2. Armar la entidad (nueva o existente). Empaque no tiene
        //    navegaciones, así que no hay riesgo de tracking doble.
        Empaque entidad = Empaque ?? new Empaque();
        entidad.Nombre = Nombre.Trim();
        entidad.UnidadesPorEmpaque = unidades;
        entidad.Costo = costo;
        entidad.PorcentajeManejo = porcentaje;

        // 3. Guardar y volver si salió bien.
        ResultadoOperacion resultado = Empaque == null
            ? servicioEmpaques.Crear(entidad)
            : servicioEmpaques.Editar(entidad);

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
        if (Empaque == null)
            return;

        bool confirma = await Shell.Current.DisplayAlertAsync(
            "Eliminar empaque",
            "¿Seguro que quieres eliminarlo? Si lo usa alguna receta, no se podrá borrar.",
            "Sí, eliminar", "Cancelar");

        if (!confirma)
            return;

        ResultadoOperacion resultado = servicioEmpaques.Eliminar(Empaque.Id);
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
    /// en es), luego con la invariante (acepta "1.5"). Igual que en
    /// EditarIngredienteViewModel.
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

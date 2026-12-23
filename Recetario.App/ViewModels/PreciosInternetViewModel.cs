using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Recetario.App.Servicios;
using Recetario.Core;
using Recetario.Core.Calculo;

namespace Recetario.App.ViewModels;

/// <summary>
/// Una fila de la pantalla de aprobación: un ingrediente con sus referencias
/// de internet y el promedio propuesto. El usuario marca ☑ las que quiere
/// aplicar y toca "Aplicar precios" para escribir en la BD.
/// </summary>
public class FilaPrecioInternet
{
    public int IngredienteId { get; set; }

    public string NombreIngrediente { get; set; } = string.Empty;

    /// <summary>Presentación del ingrediente (ej. "500 gr") para mostrar.</summary>
    public string TextoPresentacion { get; set; } = string.Empty;

    /// <summary>Referencias encontradas (texto formateado por referencia).</summary>
    public List<string> ReferenciasTexto { get; set; } = [];

    /// <summary>Promedio convertido a la presentación del ingrediente.</summary>
    public decimal? PromedioConvertido { get; set; }

    /// <summary>Error de la búsqueda de este ingrediente (si falló).</summary>
    public string? Error { get; set; }

    /// <summary>¿La búsqueda salió bien? (para mostrar ☑ o ⚠️).</summary>
    public bool Ok => string.IsNullOrEmpty(Error) && PromedioConvertido != null;

    /// <summary>¿El usuario quiere aplicar este precio?</summary>
    public bool Incluido { get; set; } = true;
}

/// <summary>
/// Pantalla de aprobación de precios de internet. Muestra, por cada ingrediente,
/// las referencias encontradas (tienda/valor), el promedio convertido a la
/// presentación del ingrediente, y deja marcar cuáles aplicar. SOLO al tocar
/// "Aplicar" se escriben los precios en la BD (nunca automático).
/// </summary>
public partial class PreciosInternetViewModel : ViewModelBase
{
    private readonly ServicioIngredientes servicioIngredientes;

    [ObservableProperty]
    private bool cargando = false;

    [ObservableProperty]
    private string textoCargando = string.Empty;

    [ObservableProperty]
    private ObservableCollection<FilaPrecioInternet> filas = [];

    [ObservableProperty]
    private string mensajeError = string.Empty;

    /// <summary>¿Hay algo que se pueda aplicar? (habilita el botón Aplicar).</summary>
    public bool TieneResultados => Filas.Any(f => f.Ok);

    /// <summary>¿Hay búsqueda en curso? (oculta botones mientras gira).</summary>
    public bool NoCargando => !Cargando;

    public PreciosInternetViewModel(ServicioIngredientes servicioIngredientes)
    {
        this.servicioIngredientes = servicioIngredientes;
    }

    /// <summary>
    /// Ejecuta la búsqueda para todos los ingredientes. Llamado al abrir la
    /// pantalla (OnAppearing) o al reintentar.
    /// </summary>
    [RelayCommand]
    private async Task BuscarAsync()
    {
        await EjecutarSeguroAsync(BuscarSeguroAsync);
    }

    private async Task BuscarSeguroAsync()
    {
        if (Cargando)
            return;

        // Lee la configuración de Ajustes (Preferences del teléfono).
        string proveedor = Preferences.Get("ajustes_proveedor", "(ninguno)");
        string apiKey = Preferences.Get("ajustes_apikey", string.Empty);
        string modelo = Preferences.Get("ajustes_modelo", string.Empty);
        string ciudad = Preferences.Get("ajustes_ciudad", "Colombia");

        if (proveedor == "(ninguno)" || string.IsNullOrWhiteSpace(apiKey))
        {
            MensajeError = "Primero configura un proveedor de IA y tu API key en Ajustes (menú lateral).";
            return;
        }

        List<Ingrediente> ingredientes = servicioIngredientes.Listar();
        if (ingredientes.Count == 0)
        {
            MensajeError = "No hay ingredientes en el catálogo.";
            return;
        }

        Cargando = true;
        MensajeError = string.Empty;
        Filas.Clear();

        try
        {
            ServicioPreciosInternet servicio = new(proveedor, apiKey, modelo, ciudad);

            foreach (Ingrediente ingrediente in ingredientes)
            {
                TextoCargando = $"Consultando {ingrediente.Nombre}...";

                ResultadoPrecioIngrediente resultado = await servicio.BuscarPrecioAsync(
                    ingrediente.Id, ingrediente.Nombre,
                    ingrediente.CantidadPresentacion,
                    ingrediente.UnidadPresentacion?.Nombre ?? "g");

                Filas.Add(CrearFila(ingrediente, resultado));
            }
        }
        finally
        {
            Cargando = false;
            TextoCargando = string.Empty;
            OnPropertyChanged(nameof(TieneResultados));
        }
    }

    /// <summary>Convierte el resultado del servicio en una fila para la pantalla.</summary>
    private static FilaPrecioInternet CrearFila(Ingrediente ingrediente, ResultadoPrecioIngrediente resultado)
    {
        string unidad = ingrediente.UnidadPresentacion?.Nombre ?? "";
        FilaPrecioInternet fila = new()
        {
            IngredienteId = ingrediente.Id,
            NombreIngrediente = ingrediente.Nombre,
            TextoPresentacion = $"Presentación: {ingrediente.CantidadPresentacion} {unidad}",
            PromedioConvertido = resultado.PromedioConvertido,
            Error = resultado.Error
        };

        foreach (ReferenciaPrecioInternet referencia in resultado.Referencias)
        {
            string producto = string.IsNullOrWhiteSpace(referencia.Producto)
                ? ""
                : $" — {referencia.Producto}";
            fila.ReferenciasTexto.Add($"• {referencia.Tienda}: ${referencia.Valor:N0} ({referencia.Cantidad} {referencia.Unidad}){producto}");
        }

        return fila;
    }

    /// <summary>
    /// Aplica los precios marcados: escribe el promedio en ValorPresentacion de
    /// cada ingrediente incluido y registra las referencias como historial.
    /// </summary>
    [RelayCommand]
    private async Task AplicarAsync()
    {
        await EjecutarSeguroAsync(AplicarSeguroAsync);
    }

    private async Task AplicarSeguroAsync()
    {
        List<FilaPrecioInternet> filasAprobadas = Filas.Where(f => f.Ok && f.Incluido).ToList();

        if (filasAprobadas.Count == 0)
        {
            MensajeError = "No hay precios marcados para aplicar.";
            return;
        }

        int aplicados = 0;
        foreach (FilaPrecioInternet fila in filasAprobadas)
        {
            Ingrediente? ingrediente = servicioIngredientes.ObtenerPorId(fila.IngredienteId);
            if (ingrediente == null || fila.PromedioConvertido == null)
                continue;

            // Fix tracking: navegaciones en null antes de Update (patrón del proyecto).
            Unidad? unidad = ingrediente.UnidadPresentacion;
            ingrediente.UnidadPresentacion = null;

            ingrediente.ValorPresentacion = fila.PromedioConvertido!.Value;
            servicioIngredientes.Editar(ingrediente);
            aplicados++;
        }

        await Shell.Current.DisplayAlertAsync(
            "Precios actualizados",
            $"Se aplicaron {aplicados} precio(s) al catálogo.",
            "OK");

        // Vuelve a la lista de ingredientes (que se refresca en OnAppearing).
        await Shell.Current.GoToAsync("..");
    }
}

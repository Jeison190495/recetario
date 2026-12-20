using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Diagnostics;
using Recetario.App.Servicios;
using Recetario.Core;
using Recetario.Core.Calculo;

namespace Recetario.App.ViewModels;

/// <summary>
/// Detalle de una receta (solo lectura) con botones editar / eliminar.
/// Recibe el Id desde la navegación (QueryProperty) y carga la receta completa.
/// </summary>
[QueryProperty(nameof(RecetaId), "id")]
public partial class DetalleRecetaViewModel : ViewModelBase
{
    private readonly ServicioRecetas servicioRecetas;
    private readonly ServicioFormulas servicioFormulas;

    // ============================================================
    // PROPIEDADES QUE LA PANTALLA MUESTRA
    // ============================================================

    /// <summary>Id que llega por navegación (?id=5). Al asignarse, dispara CargarRecetaCommand.</summary>
    [ObservableProperty]
    private int recetaId;

    [ObservableProperty]
    private Receta? receta;

    /// <summary>Texto de cabecera: nombre + categoría + dificultad.</summary>
    [ObservableProperty]
    private string titulo = string.Empty;

    [ObservableProperty]
    private string descripcion = string.Empty;

    [ObservableProperty]
    private string pesoProducto = string.Empty;

    /// <summary>Ingredientes agrupados por fuente (una sección por libro/origen).</summary>
    [ObservableProperty]
    private List<Fuente> fuentes = [];

    [ObservableProperty]
    private List<Proceso> procesos = [];

    // ============================================================
    // FÓRMULAS (toggle Panadero / Pastelero)
    // ============================================================

    /// <summary>
    /// Fórmula por fuente, ya calculada según la vista activa.
    /// Vacía = no se ha calculado nada todavía (el usuario no tocó el toggle).
    /// </summary>
    [ObservableProperty]
    private List<FormulaFuenteVista> formulas = [];

    /// <summary>
    /// Vista activa: "Panadero" (% sobre el primer ingrediente) o "Pastelero"
    /// (% del total). El Picker de la pantalla se llena con estos dos textos.
    /// </summary>
    public List<string> VistasDisponibles { get; } = ["Panadero 🍞", "Pastelero 🎂"];

    /// <summary>Índice seleccionado en el picker; al cambiar, recalcula.</summary>
    [ObservableProperty]
    private int indiceVistaSeleccionada;

    /// <summary>Al cambiar el toggle, recalcula la fórmula con la nueva vista.</summary>
    partial void OnIndiceVistaSeleccionadaChanged(int value)
    {
        CalcularFormulas();
    }

    public DetalleRecetaViewModel(ServicioRecetas servicioRecetas, ServicioFormulas servicioFormulas)
    {
        this.servicioRecetas = servicioRecetas;
        this.servicioFormulas = servicioFormulas;
    }

    /// <summary>Cuando llega el Id por navegación, carga la receta.</summary>
    partial void OnRecetaIdChanged(int value)
    {
        CargarRecetaCommand.Execute(null);
    }

    // ============================================================
    // COMANDOS
    // ============================================================

    /// <summary>
    /// Carga la receta completa desde la BD y llena las propiedades de la pantalla.
    /// </summary>
    [RelayCommand]
    private async Task CargarRecetaAsync()
    {
        await EjecutarSeguroAsync(CargarRecetaSeguroAsync);
    }

    private async Task CargarRecetaSeguroAsync()
    {
        // TODO(Jeison): implementar.
        // 1. var receta = servicioRecetas.ObtenerPorId(RecetaId);
        Receta? receta = servicioRecetas.ObtenerPorId(RecetaId);
        // 2. Si es null → volver atrás: await Shell.Current.GoToAsync("..");
        if (receta == null)
        {
            await Shell.Current.GoToAsync("..");
            return;
        }
        // 3. Si no: Receta = receta; y llenar Titulo, Descripcion, PesoProducto,
        Receta = receta;
        Titulo = $"{receta.Nombre} ({receta.Categoria?.Nombre})";
        Descripcion = receta.Descripcion ?? string.Empty;
        PesoProducto = $"{receta.PesoProducto} g por unidad";

        //    Fuentes y Procesos con los datos de la receta.
        //    Titulo sugerido: $"{receta.Nombre} ({receta.Categoria?.Nombre})"
        //    PesoProducto: $"{receta.PesoProducto} g por unidad"
        Fuentes = receta.Fuentes;
        Procesos = receta.Procesos.OrderBy(p => p.Orden).ToList();
        PesoProducto = $"{receta.PesoProducto} g por unidad";

        // Si el toggle ya tenía una vista elegida, recalcular con los datos nuevos.
        CalcularFormulas();
    }

    /// <summary>
    /// Calcula la fórmula de cada fuente con la vista activa del toggle.
    /// Si algo falla (ej. un ingrediente en "und" que no se puede convertir a
    /// gramos), deja Formulas vacía y muestra el error — no tumba la pantalla.
    /// </summary>
    private void CalcularFormulas()
    {
        List<FormulaFuenteVista> resultado = new List<FormulaFuenteVista>();

        foreach (Fuente fuente in Fuentes)
        {
            try
            {
                List<RenglonFormula> renglones = IndiceVistaSeleccionada == 0
                    ? servicioFormulas.CalcularVistaPanadero(fuente)
                    : servicioFormulas.CalcularVistaPastelero(fuente);

                resultado.Add(new FormulaFuenteVista
                {
                    NombreFuente = fuente.Nombre,
                    Renglones = renglones
                });
            }
            catch (ArgumentException ex)
            {
                // Fuente problemática: se omite y se avisa (no tumba la pantalla).
                Debug.WriteLine($"Fórmula omitida para '{fuente.Nombre}': {ex.Message}");
            }
        }

        Formulas = resultado;
    }
    /// <summary>
    /// Botón "Editar": navega a la pantalla de edición con el Id actual.
    /// </summary>
    [RelayCommand]
    private async Task EditarRecetaAsync()
    {
        // TODO(Jeison): implementar.
        //   await Shell.Current.GoToAsync($"recetas/editar?id={RecetaId}");
        await Shell.Current.GoToAsync($"recetas/editar?id={RecetaId}");

    }

    /// <summary>
    /// Botón "Eliminar": pide confirmación y, si acepta, borra y vuelve a la lista.
    /// </summary>
    [RelayCommand]
    private async Task EliminarRecetaAsync()
    {
        await EjecutarSeguroAsync(EliminarRecetaSeguroAsync);
    }
    private async Task EliminarRecetaSeguroAsync()
    {
        // TODO(Jeison): implementar.
        // 1. Confirmar con el usuario:
        //      bool confirma = await Shell.Current.DisplayAlert(
        //          "Eliminar receta", "¿Seguro que quieres eliminarla? No se puede deshacer.",
        //          "Sí, eliminar", "Cancelar");
        bool confirma = await Shell.Current.DisplayAlertAsync(
            "Eliminar receta", "¿Seguro que quieres eliminarla? No se puede deshacer.",
            "Sí, eliminar", "Cancelar");
        // 2. Si confirma: var resultado = servicioRecetas.Eliminar(RecetaId);
        if (confirma)
        {
            var resultado = servicioRecetas.Eliminar(RecetaId);
            // 3. Si resultado.Exito → await Shell.Current.GoToAsync("..");
            if (resultado.Exito)
            {
                await Shell.Current.GoToAsync("..");
            }
            else
            {
                //    Si no → mostrar resultado.Errores con DisplayAlert.
                await Shell.Current.DisplayAlertAsync("Error", string.Join("\n", resultado.Errores), "OK");
            }
        }
    }
}

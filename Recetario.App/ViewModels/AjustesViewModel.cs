using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Recetario.App.ViewModels;

/// <summary>
/// Ajustes de la app. Por ahora solo guarda la configuración opcional de
/// búsqueda de precios por internet: proveedor, API key y modelo.
/// La llave se guarda SOLO en el teléfono (Preferences), nunca en el código
/// ni en GitHub. Si queda vacía, la app funciona igual (todo es local).
/// </summary>
public partial class AjustesViewModel : ViewModelBase
{
    /// <summary>Proveedores de IA que la app soporta hoy.</summary>
    public static readonly string[] Proveedores =
        ["(ninguno)", "Globant GEAI", "OpenAI", "Anthropic", "Google Gemini"];

    public AjustesViewModel()
    {
        // Al abrir la pantalla se muestran los valores ya guardados (si hay).
        proveedor = Preferences.Get("ajustes_proveedor", "(ninguno)");
        apiKey = Preferences.Get("ajustes_apikey", string.Empty);
        modelo = Preferences.Get("ajustes_modelo", string.Empty);
        ciudad = Preferences.Get("ajustes_ciudad", string.Empty);
    }

    /// <summary>Lista para el picker de proveedor.</summary>
    public string[] NombresProveedores => Proveedores;

    [ObservableProperty]
    private string proveedor;

    /// <summary>Índice del picker (0 = "(ninguno)" = sin búsqueda por internet).</summary>
    public int IndiceProveedor
    {
        get => Array.IndexOf(Proveedores, Proveedor);
        set
        {
            if (value >= 0)
            {
                Proveedor = Proveedores[value];
            }
        }
    }

    [ObservableProperty]
    private string apiKey;

    [ObservableProperty]
    private string modelo;

    /// <summary>Ciudad para la búsqueda de precios (texto libre, ej. "Bogotá").</summary>
    [ObservableProperty]
    private string ciudad;

    /// <summary>¿Hay proveedor configurado? (para el texto de estado).</summary>
    public bool TieneProveedor => Proveedor != "(ninguno)" && !string.IsNullOrWhiteSpace(ApiKey);

    /// <summary>Texto de estado que ve el usuario.</summary>
    public string TextoEstado => TieneProveedor
        ? $"✅ Configurado: {Proveedor}"
        : "⚪ Sin configurar — la app funciona igual, todo es local.";

    partial void OnProveedorChanged(string value)
    {
        OnPropertyChanged(nameof(IndiceProveedor));
        RefrescarEstado();
    }

    partial void OnApiKeyChanged(string value) => RefrescarEstado();

    partial void OnModeloChanged(string value) => RefrescarEstado();

    private void RefrescarEstado()
    {
        OnPropertyChanged(nameof(TieneProveedor));
        OnPropertyChanged(nameof(TextoEstado));
    }

    /// <summary>Guarda en Preferences del teléfono (no en la BD, no en GitHub).</summary>
    [RelayCommand]
    private void Guardar()
    {
        Preferences.Set("ajustes_proveedor", Proveedor);
        Preferences.Set("ajustes_apikey", ApiKey ?? string.Empty);
        Preferences.Set("ajustes_modelo", Modelo ?? string.Empty);
        Preferences.Set("ajustes_ciudad", Ciudad ?? string.Empty);
        RefrescarEstado();
    }
}

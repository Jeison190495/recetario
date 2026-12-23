using CommunityToolkit.Mvvm.ComponentModel;
using Recetario.Core;

namespace Recetario.App.ViewModels;

/// <summary>
/// Una fuente con su flag de selección (checkbox) para la tabla comparativa.
/// Es solo un "sobre" para la pantalla — no vive en la BD.
/// Hereda de ObservableObject para que la marca ☑/☐ se repinte cuando
/// Incluida cambia (si no, el checkbox "no responde" al tap).
/// </summary>
public partial class FuenteSeleccionVista : ObservableObject
{
    /// <summary>Nombre para mostrar en el checkbox.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>¿Se muestra esta fuente en las tablas? (todas vienen marcadas).</summary>
    [ObservableProperty]
    private bool incluida = true;

    /// <summary>Símbolo que muestra el selector: ☑ marcada, ☐ desmarcada.</summary>
    public string Marca => Incluida ? "☑" : "☐";

    /// <summary>Cuando cambia Incluida, la marca también (la UI no la recalcula sola).</summary>
    partial void OnIncluidaChanged(bool value) => OnPropertyChanged(nameof(Marca));

    /// <summary>La fuente real (para calcular con ella cuando está marcada).</summary>
    public Fuente? Fuente { get; set; }
}

/// <summary>
/// Una fila de la tabla comparativa de ingredientes. La fila 0 es el
/// encabezado (nombres de las fuentes); el resto son ingredientes con su
/// valor en cada fuente (vacío si la fuente no lo usa).
/// </summary>
public class FilaComparativaVista
{
    /// <summary>¿Es la fila de encabezado? (para darle estilo distinto).</summary>
    public bool EsEncabezado { get; set; }

    /// <summary>Primera columna: "Ingrediente" (encabezado) o el nombre del ingrediente.</summary>
    public string PrimeraColumna { get; set; } = string.Empty;

    /// <summary>Valores de las columnas de fuentes (uno por fuente seleccionada).</summary>
    public List<string> Valores { get; set; } = [];
}

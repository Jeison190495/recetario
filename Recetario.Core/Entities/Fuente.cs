namespace Recetario.Core;

/// <summary>De dónde salió la receta: libro, internet, propia, regalo.</summary>
public class Fuente
{
    public int Id { get; set; }

    public int RecetaId { get; set; }
    public Receta? Receta { get; set; }

    /// <summary>Ej. "Libro Repostería Francesa", "Tía Mary".</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Libro / Internet / Propia / Regalo.</summary>
    public string TipoOrigen { get; set; } = string.Empty;

    /// <summary>Si salió de internet.</summary>
    public string? Url { get; set; }

    // Navegación: cada fuente tiene sus propias cantidades de ingredientes.
    public List<RecetaIngrediente> Ingredientes { get; set; } = [];
}

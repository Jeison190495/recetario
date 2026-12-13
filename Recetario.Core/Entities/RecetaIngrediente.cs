namespace Recetario.Core;

/// <summary>
/// Tabla puente: una fila por ingrediente de una fuente de la receta.
/// </summary>
public class RecetaIngrediente
{
    public int Id { get; set; }

    public int FuenteId { get; set; }
    public Fuente? Fuente { get; set; }

    public int IngredienteId { get; set; }
    public Ingrediente? Ingrediente { get; set; }

    /// <summary>Una sola cantidad (no List&lt;decimal&gt;).</summary>
    public decimal Cantidad { get; set; }

    public int UnidadId { get; set; }
    public Unidad? Unidad { get; set; }

    /// <summary>% dentro de la fórmula (baker's percentage).</summary>
    public decimal Porcentaje { get; set; }
}

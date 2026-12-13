namespace Recetario.Core;

/// <summary>Cálculo de costo por corrida de producción (histórico).</summary>
public class Costo
{
    public int Id { get; set; }

    public int RecetaId { get; set; }
    public Receta? Receta { get; set; }

    /// <summary>Unidades a producir.</summary>
    public int Pax { get; set; }

    public DateTime FechaCalculo { get; set; }

    // Navegación: los renglones del cálculo.
    public List<ConceptoCosto> Conceptos { get; set; } = [];
}

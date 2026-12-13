namespace Recetario.Core;

/// <summary>
/// Renglón del costo: materia prima, merma, mano de obra, ganancia, empaque.
/// </summary>
public class ConceptoCosto
{
    public int Id { get; set; }

    public int CostoId { get; set; }
    public Costo? Costo { get; set; }

    /// <summary>Nombre del renglón.</summary>
    public string Concepto { get; set; } = string.Empty;

    /// <summary>Valor del renglón.</summary>
    public decimal Cantidad { get; set; }

    /// <summary>¿Cantidad es un % (ganancia) o un valor fijo (mano de obra)?</summary>
    public bool EsPorcentaje { get; set; }
}

namespace Recetario.Core;

/// <summary>
/// Conversión dirigida entre unidades (ej. taza → ml con factor 240).
/// Para invertir, el motor busca la inversa o compone conversiones
/// pasando por una unidad base (g o ml).
/// </summary>
public class ConversionUnidad
{
    public int Id { get; set; }

    public int UnidadOrigenId { get; set; }
    public Unidad? UnidadOrigen { get; set; }

    public int UnidadDestinoId { get; set; }
    public Unidad? UnidadDestino { get; set; }

    /// <summary>Ej. 240 (1 taza = 240 ml).</summary>
    public decimal Factor { get; set; }
}

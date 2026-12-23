namespace Recetario.Core;

/// <summary>
/// Precio de mercado de un ingrediente, tomado de una tienda concreta.
/// Sirve para dos cosas:
///   1. Historial: de dónde salió el precio que tiene el ingrediente hoy.
///   2. Futuro: si se activa la búsqueda por internet (API key del usuario),
///      aquí se guardarían las referencias que devuelva el servicio.
/// </summary>
public class PrecioReferencia
{
    public int Id { get; set; }

    /// <summary>Ingrediente al que pertenece este precio.</summary>
    public int IngredienteId { get; set; }
    public Ingrediente? Ingrediente { get; set; }

    /// <summary>Valor del producto en la tienda (por su presentación).</summary>
    public decimal Valor { get; set; }

    /// <summary>Tienda o lugar donde se vio el precio (ej. "D1", "Éxito").</summary>
    public string Tienda { get; set; } = string.Empty;

    /// <summary>Fecha de la referencia (cuándo se consultó/vio el precio).</summary>
    public DateTime Fecha { get; set; }

    /// <summary>Ciudad donde se vio el precio (texto libre, ej. "Bogotá").</summary>
    public string? Ciudad { get; set; }
}

namespace Recetario.Core;

/// <summary>
/// Ingrediente con su presentación comercial (cantidad + unidad) y precio.
/// La "presentación" es lo que se compra: ej. un paquete que trae 500 g.
/// </summary>
public class Ingrediente
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;

    /// <summary>
    /// Cuánto trae la presentación, en números (ej. 500 si el paquete
    /// trae 500 g). Estructurado para poder hacer la regla de 3 del costo
    /// sin parsear el texto de Presentacion.
    /// </summary>
    public decimal CantidadPresentacion { get; set; }

    /// <summary>Unidad de la presentación (g, kg, ml, lt...). Del catálogo.</summary>
    public int UnidadPresentacionId { get; set; }
    public Unidad? UnidadPresentacion { get; set; }

    /// <summary>Precio de esa presentación.</summary>
    public decimal ValorPresentacion { get; set; }
}

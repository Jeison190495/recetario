namespace Recetario.Core;

/// <summary>Ingrediente con su presentación comercial y precio.</summary>
public class Ingrediente
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Ej. "paquete 500 g", "litro".</summary>
    public string Presentacion { get; set; } = string.Empty;

    /// <summary>Precio de esa presentación.</summary>
    public decimal ValorPresentacion { get; set; }
}

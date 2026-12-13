namespace Recetario.Core;

/// <summary>Catálogo de unidades de medida (g, kg, ml, L, taza, cucharada, oz, lb, und...).</summary>
public class Unidad
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

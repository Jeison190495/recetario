namespace Recetario.Core;

/// <summary>Catálogo de categorías de receta (ej. bizcochos, cremas, galletas).</summary>
public class Categoria
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

namespace Recetario.Core;

/// <summary>Catálogo de dificultad de la receta (ej. fácil, media, avanzada).</summary>
public class Dificultad
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

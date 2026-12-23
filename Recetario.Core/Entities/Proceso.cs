namespace Recetario.Core;

/// <summary>Un paso de la receta, con su orden para conservar la secuencia.</summary>
public class Proceso
{
    public int Id { get; set; }

    public int RecetaId { get; set; }
    public Receta? Receta { get; set; }

    /// <summary>Para conservar el orden de los pasos.</summary>
    public int Orden { get; set; }

    /// <summary>El paso en sí.</summary>
    public string Descripcion { get; set; } = string.Empty;
}

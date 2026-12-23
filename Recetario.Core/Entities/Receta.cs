namespace Recetario.Core;

/// <summary>
/// Receta de pastelería. En BD solo se guarda lo que el usuario digita;
/// los totales y porcentajes agregados se calculan en vivo en Core.
/// </summary>
public class Receta
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }

    /// <summary>Peso final por unidad en gramos.</summary>
    public decimal PesoProducto { get; set; }

    public int CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    public int DificultadId { get; set; }
    public Dificultad? Dificultad { get; set; }

    /// <summary>
    /// Empaque del catálogo (caja de 6, bolsa individual...).
    /// Null = no requiere empaque. El cálculo de cuántas cajas
    /// (Ceiling de pax / UnidadesPorEmpaque) lo hace la calculadora de costos.
    /// </summary>
    public int? EmpaqueId { get; set; }
    public Empaque? Empaque { get; set; }

    public DateTime FechaCreacion { get; set; }

    // Navegación
    public List<Fuente> Fuentes { get; set; } = [];
    public List<Proceso> Procesos { get; set; } = [];
    public List<Costo> Costos { get; set; } = [];
}

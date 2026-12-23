namespace Recetario.Core;

/// <summary>
/// Tipo de empaque del catálogo: caja de 6 macarons, caja de 12, bolsa individual...
/// La receta lo referencia con EmpaqueId (null = no requiere empaque).
/// </summary>
public class Empaque
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Cuántas unidades del producto caben (6, 12, 24...).</summary>
    public int UnidadesPorEmpaque { get; set; }

    /// <summary>Precio del empaque (la caja/bolsa en sí).</summary>
    public decimal Costo { get; set; }

    /// <summary>% extra por manejo/transporte (ej. 5 o 10).</summary>
    public decimal PorcentajeManejo { get; set; }
}

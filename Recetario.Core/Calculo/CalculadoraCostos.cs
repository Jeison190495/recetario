using Recetario.Core;

namespace Recetario.Core.Calculo;

/// <summary>
/// Resultado de un renglón del costo (materia prima, merma, mano de obra,
/// ganancia, empaque) con su participación % sobre el total.
/// </summary>
public class RenglonCosto
{
    public string Concepto { get; set; } = string.Empty;

    /// <summary>Valor del renglón por unidad.</summary>
    public decimal ValorPorUnidad { get; set; }

    /// <summary>% que representa este renglón sobre el costo total por unidad.</summary>
    public decimal PorcentajeParticipacion { get; set; }
}

/// <summary>
/// Salida completa del cálculo de costos para una corrida (PAX).
/// </summary>
public class ResultadoCosto
{
    public decimal MateriaPrimaPorUnidad { get; set; }
    public decimal MermaPorUnidad { get; set; }
    public decimal ManoObraPorUnidad { get; set; }
    public decimal SubtotalPorUnidad { get; set; }      // MP + merma + MO
    public decimal GananciaPorUnidad { get; set; }
    public decimal EmpaquePorUnidad { get; set; }       // recuperación, va DESPUÉS de la ganancia
    public decimal PrecioPorUnidad { get; set; }        // subtotal + ganancia + empaque
    public decimal TotalPax { get; set; }               // precio por unidad × PAX

    /// <summary>Detalle por renglón con % de participación (para la UI).</summary>
    public List<RenglonCosto> Renglones { get; set; } = [];
}

/// <summary>
/// Motor de costos: materia prima (recuperación) + merma + mano de obra
/// + ganancia % + empaque después de la ganancia. Todo decimal, todo puro.
/// </summary>
public class CalculadoraCostos(ConversionService conversiones, Unidad gramo)
{
    // La unidad base de masa (gr) viene del catálogo, no se inventa aquí:
    // el ConversionService compara por Id, así que hay que pasarle la MISMA
    // instancia/Id que está en la BD.
    private readonly Unidad Gramo = gramo ?? throw new ArgumentNullException(nameof(gramo));

    /// <summary>
    /// Calcula el costo de una receta para un número de unidades (PAX).
    /// </summary>
    /// <param name="receta">La receta (da el empaque y el peso del producto).</param>
    /// <param name="fuente">La fuente cuyos ingredientes se cobran
    /// (equivalente a la columna "receta a calcular" de la hoja).</param>
    /// <param name="pax">Cuántas unidades se van a producir.</param>
    /// <param name="conceptos">Los 3 renglones configurables: Merma (%, ej. 10),
    /// Mano de obra (valor fijo por unidad), Ganancia (%, ej. 80).</param>
    public ResultadoCosto Calcular(Receta receta, Fuente fuente, int pax, List<ConceptoCosto> conceptos)
    {
        // ================================================================
        // VALIDACIONES fail-fast (mismo espíritu que ConversionService):
        // si algo está mal, truena AQUÍ y no a mitad del cálculo.
        // ================================================================
        if (pax <= 0)
            throw new ArgumentException("El número de unidades (PAX) debe ser mayor que cero.");
        if (receta.PesoProducto <= 0)
            throw new ArgumentException("El peso del producto de la receta debe ser mayor que cero.");
        if (fuente.Ingredientes == null || !fuente.Ingredientes.Any())
            throw new ArgumentException("La fuente debe tener al menos un ingrediente.");
        if (conceptos == null || conceptos.Count != 3)
            throw new ArgumentException("Debe haber exactamente tres conceptos: merma, mano de obra y ganancia.");
        if (!conceptos.Any(c => c.Concepto.Equals("Merma", StringComparison.OrdinalIgnoreCase) && c.EsPorcentaje))
            throw new ArgumentException("Debe haber un concepto de Merma con EsPorcentaje = true.");
        if (!conceptos.Any(c => c.Concepto.Equals("Mano de obra", StringComparison.OrdinalIgnoreCase) && !c.EsPorcentaje))
            throw new ArgumentException("Debe haber un concepto de Mano de obra con EsPorcentaje = false.");
        if (!conceptos.Any(c => c.Concepto.Equals("Ganancia", StringComparison.OrdinalIgnoreCase) && c.EsPorcentaje))
            throw new ArgumentException("Debe haber un concepto de Ganancia con EsPorcentaje = true.");

        // ================================================================
        // MATERIA PRIMA (la regla de 3 de tu hoja)
        // ---------------------------------------------------------------
        // Por cada ingrediente de la fuente:
        //   a) gramos de la receta: convertir la Cantidad del renglón a gr
        //   b) costo por gramo: precio de la presentación ÷ gramos que trae
        //   c) costo del renglón: gramos de la receta × costo por gramo
        // Suma de todos los renglones = materia prima TOTAL de la corrida.
        // Dividido por pax = materia prima POR UNIDAD.
        // ================================================================

        decimal materiaPrimaTotal = 0m;

        foreach (RecetaIngrediente renglon in fuente.Ingredientes)
        {
            // Validaciones por renglón: si falta una unidad, avisar CLARO
            // (y no reventar con NullReferenceException dentro de Convertir).
            if (renglon.Unidad == null)
            {
                throw new ArgumentException(
                    $"El ingrediente '{renglon.Ingrediente?.Nombre ?? "(sin nombre)"}' no tiene unidad asignada en la receta.");
            }

            Ingrediente ingrediente = renglon.Ingrediente
                ?? throw new ArgumentException("Hay un renglón de la receta sin ingrediente asignado.");

            if (ingrediente.UnidadPresentacion == null)
            {
                throw new ArgumentException(
                    $"El ingrediente '{ingrediente.Nombre}' no tiene unidad de presentación (edítalo y asígnale una).");
            }

            // --- Punto a: gramos que usa la receta -----------------------
            // Ej.: la receta pide 1 kg → Convertir lo pasa a 1.000 g.
            decimal gramosReceta = conversiones.Convertir(renglon.Cantidad, renglon.Unidad, Gramo);

            // --- Punto b: costo por gramo del ingrediente ----------------
            // La presentación también puede venir en otra unidad (ej. un
            // paquete de 0.5 kg), así que también se convierte a gramos.
            decimal gramosPresentacion = conversiones.Convertir(
                ingrediente.CantidadPresentacion,
                ingrediente.UnidadPresentacion,
                Gramo);

            if (gramosPresentacion == 0m)
            {
                throw new ArgumentException(
                    $"El ingrediente '{ingrediente.Nombre}' tiene una presentación de 0 (edítalo y ponle cuánto trae el paquete y su precio).");
            }

            decimal costoPorGramo = ingrediente.ValorPresentacion / gramosPresentacion;

            // --- Punto c: costo de este ingrediente ----------------------
            decimal costoIngrediente = gramosReceta * costoPorGramo;

            materiaPrimaTotal += costoIngrediente;
        }

        // La materia prima de TODA la corrida, repartida entre las pax:
        decimal materiaPrimaPorUnidad = materiaPrimaTotal / pax;

        // ================================================================
        // MERMA (pérdida de producción, ej. 10%)
        // ---------------------------------------------------------------
        // Se aplica sobre la materia prima POR UNIDAD: es la parte de la
        // masa/dinero que se pierde al hornear, manipular, etc.
        // ================================================================
        decimal porcentajeMerma = conceptos.First(c => c.Concepto.Equals("Merma", StringComparison.OrdinalIgnoreCase)).Cantidad;
        decimal mermaPorUnidad = materiaPrimaPorUnidad * (porcentajeMerma / 100m);

        // ================================================================
        // MANO DE OBRA (valor fijo por unidad, ya viene en el concepto)
        // ================================================================
        decimal manoObraPorUnidad = conceptos.First(c => c.Concepto.Equals("Mano de obra", StringComparison.OrdinalIgnoreCase)).Cantidad;

        // ================================================================
        // SUBTOTAL: lo que cuesta PRODUCIR una unidad
        // ================================================================
        decimal subtotalPorUnidad = materiaPrimaPorUnidad + mermaPorUnidad + manoObraPorUnidad;

        // ================================================================
        // GANANCIA (% sobre el subtotal, SIN empaque)
        // ================================================================
        decimal porcentajeGanancia = conceptos.First(c => c.Concepto.Equals("Ganancia", StringComparison.OrdinalIgnoreCase)).Cantidad;
        decimal gananciaPorUnidad = subtotalPorUnidad * (porcentajeGanancia / 100m);

        // ================================================================
        // EMPAQUE (recuperación, DESPUÉS de la ganancia)
        // ---------------------------------------------------------------
        // Solo si la receta tiene empaque. Se compran cajas COMPLETAS
        // (Ceiling), se les suma el % de manejo, y se reparte entre las pax.
        // NO recibe ganancia: es solo recuperación del gasto.
        // ================================================================
        decimal empaquePorUnidad = 0m;

        if (receta.Empaque != null)
        {
            // 17 pax con caja de 6 → 2.83 cajas → se cobran 3 completas.
            decimal cajas = Math.Ceiling(pax / (decimal)receta.Empaque.UnidadesPorEmpaque);

            // El % de manejo encarece el empaque (transporte, manipulación).
            decimal costoTotalEmpaque = cajas * receta.Empaque.Costo * (1m + receta.Empaque.PorcentajeManejo / 100m);

            empaquePorUnidad = costoTotalEmpaque / pax;
        }

        // ================================================================
        // PRECIO FINAL (redondeo SOLO al final, a 2 decimales)
        // ================================================================
        decimal precioPorUnidad = Math.Round(subtotalPorUnidad + gananciaPorUnidad + empaquePorUnidad, 2);
        decimal totalPax = Math.Round(precioPorUnidad * pax, 2);

        // ================================================================
        // RENGLONES con % de participación (para la UI)
        // ---------------------------------------------------------------
        // Cada renglón muestra qué parte del precio final representa.
        // ================================================================
        List<RenglonCosto> renglones =
        [
            new RenglonCosto { Concepto = "Materia prima", ValorPorUnidad = Math.Round(materiaPrimaPorUnidad, 2) },
            new RenglonCosto { Concepto = "Merma",         ValorPorUnidad = Math.Round(mermaPorUnidad, 2) },
            new RenglonCosto { Concepto = "Mano de obra",  ValorPorUnidad = Math.Round(manoObraPorUnidad, 2) },
            new RenglonCosto { Concepto = "Ganancia",      ValorPorUnidad = Math.Round(gananciaPorUnidad, 2) },
            new RenglonCosto { Concepto = "Empaque",       ValorPorUnidad = Math.Round(empaquePorUnidad, 2) },
        ];

        foreach (RenglonCosto renglon in renglones)
        {
            renglon.PorcentajeParticipacion = precioPorUnidad == 0m
                ? 0m
                : Math.Round(renglon.ValorPorUnidad / precioPorUnidad * 100m, 2);
        }

        return new ResultadoCosto
        {
            MateriaPrimaPorUnidad = materiaPrimaPorUnidad,
            MermaPorUnidad = mermaPorUnidad,
            ManoObraPorUnidad = manoObraPorUnidad,
            SubtotalPorUnidad = subtotalPorUnidad,
            GananciaPorUnidad = gananciaPorUnidad,
            EmpaquePorUnidad = empaquePorUnidad,
            PrecioPorUnidad = precioPorUnidad,
            TotalPax = totalPax,
            Renglones = renglones,
        };
    }
}

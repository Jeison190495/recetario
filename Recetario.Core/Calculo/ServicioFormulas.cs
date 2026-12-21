using Recetario.Core;

namespace Recetario.Core.Calculo;

/// <summary>
/// Un renglón de la fórmula: el ingrediente con su cantidad en gramos
/// y el porcentaje según la vista que se esté calculando.
/// </summary>
public class RenglonFormula
{
    /// <summary>Nombre del ingrediente (del catálogo).</summary>
    public string NombreIngrediente { get; set; } = string.Empty;

    /// <summary>Cantidad del ingrediente convertida a gramos.</summary>
    public decimal Gramos { get; set; }

    /// <summary>% según la vista (panadero o pastelero).</summary>
    public decimal Porcentaje { get; set; }
}

/// <summary>
/// Motor de fórmulas: calcula los porcentajes de una receta al vuelo
/// (nunca se guardan en la BD, son datos derivados de las cantidades).
///
/// Dos vistas:
/// - Pastelera: cada ingrediente como % del TOTAL de la fórmula (suma ~100%).
/// - Panadera: el PRIMER ingrediente de la fuente es la base (100%) y los
///   demás se expresan relativos a él. Convención de las recetas: el primer
///   ingrediente es siempre el principal (el de más gramos).
/// </summary>
public class ServicioFormulas(ConversionService conversiones, Unidad gramo)
{
    // Misma idea que en CalculadoraCostos: la unidad gramo viene del catálogo
    // (no se inventa aquí) porque ConversionService compara por Id.
    private readonly Unidad Gramo = gramo ?? throw new ArgumentNullException(nameof(gramo));

    // ============================================================
    // VISTA PASTELERA (% del total)
    // ============================================================

    /// <summary>
    /// Cada ingrediente como % del peso total de la fórmula (los % suman ~100).
    /// </summary>
    public List<RenglonFormula> CalcularVistaPastelero(Fuente fuente)
    {
        if (fuente == null) throw new ArgumentNullException(nameof(fuente));
        if (fuente.Ingredientes == null || fuente.Ingredientes.Count == 0)
            throw new ArgumentException("La Receta debe tener al menos un ingrediente.", nameof(fuente));

        // 1. Convertir todo a gramos (helper compartido por las 3 vistas).
        List<(RecetaIngrediente Ingrediente, decimal Gramos)> enGramos = ConvertirAGramos(fuente);

        // 2. Total de la fórmula (el denominador de esta vista).
        decimal totalGramos = enGramos.Sum(x => x.Gramos);
        if (totalGramos <= 0)
            throw new ArgumentException("El peso total de la fórmula debe ser mayor que cero.", nameof(fuente));

        // 3. Cada ingrediente como % del total.
        List<RenglonFormula> renglones = new List<RenglonFormula>();
        foreach ((RecetaIngrediente ri, decimal gramos) in enGramos)
        {
            renglones.Add(new RenglonFormula
            {
                NombreIngrediente = ri.Ingrediente?.Nombre ?? "(sin nombre)",
                Gramos = Math.Round(gramos, 2),
                Porcentaje = Math.Round(gramos / totalGramos * 100, 2)
            });
        }
        return renglones;
    }

    /// <summary>
    /// Convierte todos los ingredientes de la fuente a gramos.
    /// Helper compartido: las 3 vistas (pastelera, panadera, escalado) parten
    /// de los mismos gramajes, así que la conversión vive aquí UNA sola vez.
    /// Devuelve tuplas (ingrediente, gramos) para no perder el original.
    /// </summary>
    private List<(RecetaIngrediente Ingrediente, decimal Gramos)> ConvertirAGramos(Fuente fuente)
    {
        List<(RecetaIngrediente, decimal)> resultado = new List<(RecetaIngrediente, decimal)>();

        foreach (RecetaIngrediente ri in fuente.Ingredientes)
        {
            if (ri.Unidad == null)
                throw new ArgumentException($"El ingrediente '{ri.Ingrediente?.Nombre ?? "(sin nombre)"}' no tiene unidad asignada.", nameof(fuente));

            decimal gramos = conversiones.Convertir(ri.Cantidad, ri.Unidad, Gramo);
            resultado.Add((ri, gramos));
        }

        return resultado;
    }

    // ============================================================
    // VISTA PANADERA (% sobre el primer ingrediente)
    // ============================================================

    /// <summary>
    /// El PRIMER ingrediente de la fuente es la base (100%) y los demás se
    /// expresan relativos a él. Si la lista está vacía, lanza ArgumentException.
    /// </summary>
    public List<RenglonFormula> CalcularVistaPanadero(Fuente fuente)
    {
        if (fuente == null) throw new ArgumentNullException(nameof(fuente));
        if (fuente.Ingredientes == null || fuente.Ingredientes.Count == 0)
            throw new ArgumentException("La Receta debe tener al menos un ingrediente.", nameof(fuente));

        // 1. Mismos gramajes que la pastelera (helper compartido).
        List<(RecetaIngrediente Ingrediente, decimal Gramos)> enGramos = ConvertirAGramos(fuente);

        // 2. El base es el PRIMER ingrediente de la lista (convención: el
        //    primero que se agrega es el principal). Sus gramos son el denominador.
        decimal gramosBase = enGramos[0].Gramos;
        if (gramosBase <= 0)
            throw new ArgumentException(
                $"El ingrediente base '{enGramos[0].Ingrediente.Ingrediente?.Nombre ?? "(sin nombre)"}' debe pesar más de cero gramos.",
                nameof(fuente));

        // 3. Cada ingrediente como % del base (el primero sale 100% por definición).
        List<RenglonFormula> renglones = new List<RenglonFormula>();
        foreach ((RecetaIngrediente ri, decimal gramos) in enGramos)
        {
            renglones.Add(new RenglonFormula
            {
                NombreIngrediente = ri.Ingrediente?.Nombre ?? "(sin nombre)",
                Gramos = Math.Round(gramos, 2),
                Porcentaje = Math.Round(gramos / gramosBase * 100, 2)
            });
        }
        return renglones;
    }

    // ============================================================
    // ESCALADO (gramajes para un peso objetivo)
    // % pastelero × peso objetivo = gramos nuevos
    // ============================================================

    /// <summary>
    /// Escala la fórmula a un peso total objetivo (ej. receta de 1630 g →
    /// unidades de 56.6 g). Devuelve los gramajes nuevos por ingrediente.
    /// </summary>
    public List<RenglonFormula> Escalar(Fuente fuente, decimal pesoObjetivo)
    {
        if (fuente == null) throw new ArgumentNullException(nameof(fuente));
        if (fuente.Ingredientes == null || fuente.Ingredientes.Count == 0)
            throw new ArgumentException("La Receta debe tener al menos un ingrediente.", nameof(fuente));
        if (pesoObjetivo <= 0)
            throw new ArgumentException("El peso objetivo debe ser mayor que cero.", nameof(pesoObjetivo));

        // 1. Mismos gramajes que las otras vistas (helper compartido).
        List<(RecetaIngrediente Ingrediente, decimal Gramos)> enGramos = ConvertirAGramos(fuente);

        // 2. Total actual y factor de escala: cuántas veces crece (o se reduce)
        //    la fórmula para llegar al peso objetivo.
        decimal totalActual = enGramos.Sum(x => x.Gramos);
        if (totalActual <= 0)
            throw new ArgumentException("El peso total de la fórmula debe ser mayor que cero.", nameof(fuente));

        decimal factor = pesoObjetivo / totalActual;

        // 3. Cada ingrediente escalado: gramosActuales × factor.
        //    (equivale a: % pastelero × pesoObjetivo — misma matemática)
        List<RenglonFormula> renglones = new List<RenglonFormula>();
        foreach ((RecetaIngrediente ri, decimal gramos) in enGramos)
        {
            renglones.Add(new RenglonFormula
            {
                NombreIngrediente = ri.Ingrediente?.Nombre ?? "(sin nombre)",
                Gramos = Math.Round(gramos * factor, 2),
                Porcentaje = 0   // aquí lo que importa es el gramaje, no el %
            });
        }
        return renglones;
    }
}

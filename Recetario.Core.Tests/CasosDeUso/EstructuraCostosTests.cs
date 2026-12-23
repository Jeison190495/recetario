using Recetario.Core;

namespace Recetario.Core.Tests.CasosDeUso;

/// <summary>
/// Caso de uso: estructura del cálculo de costos según la regla de negocio
/// de Jeison (materia prima = recuperación + merma + mano de obra + ganancia).
/// Valida el armado de ConceptoCosto con el ejemplo real de referencia.
/// Cuando exista CalculadoraCostos en Core, estas pruebas migrarán a probar
/// el motor completo.
/// </summary>
public class EstructuraCostosTests
{
    /// <summary>
    /// Ejemplo real de Jeison (2026-12-04): 15 pax, unidad 56.6 g,
    /// materia prima 77/unidad, merma 10%, ganancia 80%.
    /// Resultado esperado: costo total 228.69/unidad, 3.430,35 para 15 pax.
    /// </summary>
    private static List<ConceptoCosto> CrearConceptosEjemploReal()
    {
        return
        [
            new ConceptoCosto { Concepto = "Materia prima", Cantidad = 77m, EsPorcentaje = false },
            new ConceptoCosto { Concepto = "Merma", Cantidad = 10m, EsPorcentaje = true },
            new ConceptoCosto { Concepto = "Mano de obra", Cantidad = 20m, EsPorcentaje = false },
            new ConceptoCosto { Concepto = "Ganancia", Cantidad = 80m, EsPorcentaje = true },
        ];
    }

    [Fact]
    public void Conceptos_EjemploReal_TienenEstructuraCorrecta()
    {
        var conceptos = CrearConceptosEjemploReal();

        Assert.Equal(4, conceptos.Count);
        Assert.Contains(conceptos, c => c.Concepto == "Materia prima" && !c.EsPorcentaje);
        Assert.Contains(conceptos, c => c.Concepto == "Merma" && c.EsPorcentaje);
        Assert.Contains(conceptos, c => c.Concepto == "Ganancia" && c.EsPorcentaje);
    }

    [Fact]
    public void Conceptos_SoloMateriaPrimaYManoDeObra_SonValoresFijos()
    {
        var conceptos = CrearConceptosEjemploReal();

        var fijos = conceptos.Where(c => !c.EsPorcentaje).ToList();

        Assert.Equal(2, fijos.Count);
        Assert.All(fijos, c => Assert.True(c.Cantidad > 0));
    }

    [Fact]
    public void Conceptos_MermaYGanancia_SonPorcentajes()
    {
        var conceptos = CrearConceptosEjemploReal();

        var porcentajes = conceptos.Where(c => c.EsPorcentaje).ToList();

        Assert.Equal(2, porcentajes.Count);
        Assert.All(porcentajes, c => Assert.InRange(c.Cantidad, 0m, 100m));
    }
}

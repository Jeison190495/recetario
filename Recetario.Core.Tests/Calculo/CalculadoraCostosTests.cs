using Recetario.Core;
using Recetario.Core.Calculo;

namespace Recetario.Core.Tests.Calculo;

/// <summary>
/// Pruebas de la calculadora de costos. El caso de referencia de Jeison
/// (hoja de cálculo real) es PRUEBA SAGRADA: si falla, se detiene el avance.
/// </summary>
public class CalculadoraCostosTests
{
    // ------------------------------------------------------------------
    // Caso de referencia de Jeison (PRUEBA SAGRADA)
    // ------------------------------------------------------------------
    // 15 pax, unidad 56.6 g, materia prima 77/unidad, merma 10%,
    // mano de obra 42.35/unidad, ganancia 80% sobre (MP + merma + MO):
    //   77 + 7.7 + 42.35 = 127.05  →  × 1.8 = 228.69/unidad
    //   × 15 pax = 3.430,35
    // ------------------------------------------------------------------

    [Fact]
    public void Calcular_CasoReferencia_Devuelve228Punto69PorUnidad()
    {
        // Escenario: 1 ingrediente (harina) cuyo costo total dé 77 × 15 = 1.155
        //   - presentación: paquete de 1.000 g a 1.000 pesos → 1 peso por gramo
        //   - la receta usa 1.155 kg → 1.155 g × 1 peso/g = 1.155 total
        //   - 1.155 / 15 pax = 77 por unidad
        Unidad gramo = new() { Id = 1, Nombre = "gr" };
        Unidad kilo = new() { Id = 2, Nombre = "kg" };

        ConversionService conversiones = new(
        [
            new ConversionUnidad
            {
                UnidadOrigenId = 2,
                UnidadOrigen = kilo,
                UnidadDestinoId = 1,
                UnidadDestino = gramo,
                Factor = 1000m,
            },
        ]);

        Ingrediente harina = new()
        {
            Id = 1,
            Nombre = "Harina",
            Presentacion = "paquete 1 kg",
            CantidadPresentacion = 1m,
            UnidadPresentacionId = 2,
            UnidadPresentacion = kilo,
            ValorPresentacion = 1000m,
        };

        RecetaIngrediente renglon = new()
        {
            Cantidad = 1.155m,
            Unidad = kilo,
            Ingrediente = harina,
        };

        Fuente fuente = new()
        {
            Nombre = "Hoja de Jeison",
            TipoOrigen = "Propia",
            Ingredientes = [renglon],
        };

        Receta receta = new()
        {
            Nombre = "Producto de prueba",
            PesoProducto = 56.6m,
            Fuentes = [fuente],
        };

        List<ConceptoCosto> conceptos =
        [
            new ConceptoCosto { Concepto = "Merma", Cantidad = 10m, EsPorcentaje = true },
            new ConceptoCosto { Concepto = "Mano de obra", Cantidad = 42.35m, EsPorcentaje = false },
            new ConceptoCosto { Concepto = "Ganancia", Cantidad = 80m, EsPorcentaje = true },
        ];

        CalculadoraCostos calculadora = new(conversiones, gramo);
        ResultadoCosto resultado = calculadora.Calcular(receta, fuente, 15, conceptos);

        // Caso de referencia exacto (hoja de Jeison):
        //   MP 77 + merma 7.7 + MO 42.35 = 127.05 → × 1.8 = 228.69/unidad
        Assert.Equal(77m, resultado.MateriaPrimaPorUnidad);
        Assert.Equal(7.7m, resultado.MermaPorUnidad);
        Assert.Equal(42.35m, resultado.ManoObraPorUnidad);
        Assert.Equal(127.05m, resultado.SubtotalPorUnidad);
        Assert.Equal(101.64m, resultado.GananciaPorUnidad);
        Assert.Equal(228.69m, resultado.PrecioPorUnidad);
        Assert.Equal(3430.35m, resultado.TotalPax);
    }
}

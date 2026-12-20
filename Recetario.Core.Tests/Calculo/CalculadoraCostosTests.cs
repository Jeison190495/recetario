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

    // ======================================================================
    // Escenario base compartido: los mismos datos del caso de referencia.
    // Cada test lo recibe y ajusta solo lo que necesita (pax, empaque...).
    // ======================================================================
    private static (CalculadoraCostos calculadora, Receta receta, Fuente fuente, List<ConceptoCosto> conceptos)
        CrearEscenarioBase()
    {
        // Escenario: 1 ingrediente (harina) cuyo costo total dé 77 × 15 = 1.155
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

        return (new CalculadoraCostos(conversiones, gramo), receta, fuente, conceptos);
    }

    // ======================================================================
    // GRUPO A — Validaciones fail-fast
    // ======================================================================

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Calcular_PaxInvalido_LanzaArgumentException(int pax)
    {
        var (calculadora, receta, fuente, conceptos) = CrearEscenarioBase();

        Assert.Throws<ArgumentException>(
            () => calculadora.Calcular(receta, fuente, pax, conceptos));
    }

    [Fact]
    public void Calcular_PesoProductoCero_LanzaArgumentException()
    {
        var (calculadora, receta, fuente, conceptos) = CrearEscenarioBase();
        receta.PesoProducto = 0m;

        Assert.Throws<ArgumentException>(
            () => calculadora.Calcular(receta, fuente, 15, conceptos));
    }

    [Fact]
    public void Calcular_FuenteSinIngredientes_LanzaArgumentException()
    {
        var (calculadora, receta, fuente, conceptos) = CrearEscenarioBase();
        fuente.Ingredientes = [];

        Assert.Throws<ArgumentException>(
            () => calculadora.Calcular(receta, fuente, 15, conceptos));
    }

    [Fact]
    public void Calcular_ConceptosIncompletos_LanzaArgumentException()
    {
        var (calculadora, receta, fuente, conceptos) = CrearEscenarioBase();
        // Se quita la Ganancia: la calculadora exige los 3 conceptos.
        conceptos.RemoveAt(2);

        Assert.Throws<ArgumentException>(
            () => calculadora.Calcular(receta, fuente, 15, conceptos));
    }

    // ======================================================================
    // GRUPO B — Empaque con cajas completas (Ceiling)
    // ======================================================================

    [Fact]
    public void Calcular_ConEmpaque_CobraCajasCompletas()
    {
        var (calculadora, receta, fuente, conceptos) = CrearEscenarioBase();
        // 17 pax con caja de 6 → Ceiling(17/6) = 3 cajas completas.
        // 3 × 1.000 × 1.10 (manejo) = 3.300 → ÷ 17 = 194.1176... → 194.12
        receta.Empaque = new Empaque
        {
            Nombre = "caja de 6",
            UnidadesPorEmpaque = 6,
            Costo = 1000m,
            PorcentajeManejo = 10m,
        };

        ResultadoCosto resultado = calculadora.Calcular(receta, fuente, 17, conceptos);

        // Ojo: la calculadora SOLO redondea PrecioPorUnidad y TotalPax;
        // EmpaquePorUnidad viaja sin redondear, así que se compara redondeado.
        Assert.Equal(194.12m, Math.Round(resultado.EmpaquePorUnidad, 2));
    }

    [Fact]
    public void Calcular_PaxExactoEnCajas_CobraCajasJustas()
    {
        var (calculadora, receta, fuente, conceptos) = CrearEscenarioBase();
        // 12 pax con caja de 6 → Ceiling(2) = 2 cajas justas, sin cobrar de más.
        // 2 × 1.000 × 1.10 = 2.200 → ÷ 12 = 183.333... → 183.33
        receta.Empaque = new Empaque
        {
            Nombre = "caja de 6",
            UnidadesPorEmpaque = 6,
            Costo = 1000m,
            PorcentajeManejo = 10m,
        };

        ResultadoCosto resultado = calculadora.Calcular(receta, fuente, 12, conceptos);

        Assert.Equal(183.33m, Math.Round(resultado.EmpaquePorUnidad, 2));
    }

    // ======================================================================
    // GRUPO C — La ganancia NO incluye el empaque
    // ======================================================================

    [Fact]
    public void Calcular_ConEmpaque_GananciaNoIncluyeEmpaque()
    {
        var (calculadora, receta, fuente, conceptos) = CrearEscenarioBase();
        receta.Empaque = new Empaque
        {
            Nombre = "caja de 6",
            UnidadesPorEmpaque = 6,
            Costo = 1000m,
            PorcentajeManejo = 10m,
        };

        ResultadoCosto resultado = calculadora.Calcular(receta, fuente, 17, conceptos);

        // La ganancia debe ser SOLO el 80% del subtotal (MP + merma + MO),
        // sin que el empaque la infle. La relación se cumple con cualquier pax.
        Assert.Equal(resultado.SubtotalPorUnidad * 0.8m, resultado.GananciaPorUnidad);
    }

    [Fact]
    public void Calcular_SinEmpaque_EmpaquePorUnidadEsCero()
    {
        var (calculadora, receta, fuente, conceptos) = CrearEscenarioBase();
        // Sin empaque: el precio es subtotal + ganancia, sin nada extra.

        ResultadoCosto resultado = calculadora.Calcular(receta, fuente, 15, conceptos);

        Assert.Equal(0m, resultado.EmpaquePorUnidad);
        Assert.Equal(228.69m, resultado.PrecioPorUnidad); // mismo caso sagrado
    }

    // ======================================================================
    // GRUPO D — Renglones y % de participación
    // ======================================================================

    [Fact]
    public void Calcular_Renglones_SumanCienPorCientoAproximado()
    {
        var (calculadora, receta, fuente, conceptos) = CrearEscenarioBase();
        receta.Empaque = new Empaque
        {
            Nombre = "caja de 6",
            UnidadesPorEmpaque = 6,
            Costo = 1000m,
            PorcentajeManejo = 10m,
        };

        ResultadoCosto resultado = calculadora.Calcular(receta, fuente, 17, conceptos);

        // Cada renglón se redondea a 2 decimales, así que la suma queda
        // cerca de 100 pero no exacta: se acepta 99–101.
        decimal sumaParticipacion = resultado.Renglones.Sum(r => r.PorcentajeParticipacion);

        Assert.True(sumaParticipacion >= 99m && sumaParticipacion <= 101m,
            $"La participación debería sumar ~100% pero dio {sumaParticipacion}");
    }

    [Fact]
    public void Calcular_SinEmpaque_RenglonEmpaqueEnCero()
    {
        var (calculadora, receta, fuente, conceptos) = CrearEscenarioBase();

        ResultadoCosto resultado = calculadora.Calcular(receta, fuente, 15, conceptos);

        RenglonCosto? renglonEmpaque = resultado.Renglones
            .FirstOrDefault(r => r.Concepto == "Empaque");

        Assert.NotNull(renglonEmpaque);
        Assert.Equal(0m, renglonEmpaque!.ValorPorUnidad);
    }
}

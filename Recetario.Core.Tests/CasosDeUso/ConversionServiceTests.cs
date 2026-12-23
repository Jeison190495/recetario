using Recetario.Core;
using Recetario.Core.Calculo;

namespace Recetario.Core.Tests.CasosDeUso;

/// <summary>
/// Pruebas del ConversionService (plan 02, módulo 2.1).
/// Casos: directa, inversa, compuesta (puente) e incompatible.
/// </summary>
public class ConversionServiceTests
{
    // ============================================================
    // HELPERS (Arrange reutilizable)
    // ============================================================

    // Catálogo de unidades de prueba. Los Id solo importan para
    // diferenciar unidades entre sí (el service compara por Id).
    private static Unidad Unidad(int id, string nombre)
    {
        return new Unidad { Id = id, Nombre = nombre };
    }

    // Arma el service con un mini-catálogo realista:
    // masa: kg → g | volumen: L → ml | cocina: taza → ml, oz → g
    private static ConversionService CrearServicio()
    {
        Unidad kg = Unidad(1, "kilogramo");
        Unidad g = Unidad(2, "gramo");
        Unidad l = Unidad(3, "litro");
        Unidad ml = Unidad(4, "mililitro");
        Unidad taza = Unidad(5, "taza");
        Unidad oz = Unidad(6, "onza");
        Unidad lb = Unidad(7, "libra");

        List<ConversionUnidad> conversiones =
        [
            new ConversionUnidad { UnidadOrigen = kg, UnidadOrigenId = kg.Id, UnidadDestino = g, UnidadDestinoId = g.Id, Factor = 1000m },
            new ConversionUnidad { UnidadOrigen = l, UnidadOrigenId = l.Id, UnidadDestino = ml, UnidadDestinoId = ml.Id, Factor = 1000m },
            new ConversionUnidad { UnidadOrigen = taza, UnidadOrigenId = taza.Id, UnidadDestino = ml, UnidadDestinoId = ml.Id, Factor = 240m },
            new ConversionUnidad { UnidadOrigen = oz, UnidadOrigenId = oz.Id, UnidadDestino = g, UnidadDestinoId = g.Id, Factor = 28.35m },
            new ConversionUnidad { UnidadOrigen = kg, UnidadOrigenId = kg.Id, UnidadDestino = lb, UnidadDestinoId = lb.Id, Factor = 2.2046m },
        ];

        return new ConversionService(conversiones);
    }

    // ============================================================
    // [Theory] — misma lógica, varios datos con InlineData
    // ============================================================

    // DIRECTA: la fila kg→g existe tal cual en el catálogo.
    [Theory]
    [InlineData(1, 1000)]       // 1 kg → 1000 g
    [InlineData(2, 2000)]       // 2 kg → 2000 g
    [InlineData(0.5, 500)]      // 0.5 kg → 500 g
    public void Convertir_KgAG_ConvierteDirecto(decimal cantidad, decimal esperado)
    {
        // TODO: Arrange — CrearServicio() + unidades kg (Id 1) y g (Id 2)
        ConversionService servicio = CrearServicio();
        Unidad kg = Unidad(1, "kilogramo");
        Unidad g = Unidad(2, "gramo");
        // TODO: Act — servicio.Convertir(cantidad, kg, g)
        decimal resultado = servicio.Convertir(cantidad, kg, g);
        // TODO: Assert — Assert.Equal(esperado, resultado)
        Assert.Equal(esperado, resultado);
    }

    // INVERSA: la fila guardada es kg→g, pero tú pides g→kg.
    // El service no la encuentra directa; busca la inversa y usa 1/factor.
    [Theory]
    [InlineData(1000, 1)]       // 1000 g → 1 kg
    [InlineData(500, 0.5)]      // 500 g → 0.5 kg
    public void Convertir_GAKg_ConvierteInversa(decimal cantidad, decimal esperado)
    {
        // TODO: Arrange — unidades g (Id 2) y kg (Id 1)
        ConversionService servicio = CrearServicio();
        Unidad g = Unidad(2, "gramo");
        Unidad kg = Unidad(1, "kilogramo");
        // TODO: Act — servicio.Convertir(cantidad, g, kg)
        decimal resultado = servicio.Convertir(cantidad, g, kg);
        // TODO: Assert — Assert.Equal(esperado, resultado)
        Assert.Equal(esperado, resultado);
    }

    // ============================================================
    // [Fact] — casos únicos
    // ============================================================

    // DIRECTA de volumen: 1 taza = 240 ml.
    [Fact]
    public void Convertir_TazaAMl_ConvierteDirecto()
    {
        // TODO: Arrange — unidades taza (Id 5) y ml (Id 4)
        ConversionService servicio = CrearServicio();
        Unidad taza = Unidad(5, "taza");
        Unidad ml = Unidad(4, "mililitro");
        // TODO: Act — Convertir(1, taza, ml)
        decimal resultado = servicio.Convertir(1, taza, ml);
        // TODO: Assert — Assert.Equal(240m, resultado)
        Assert.Equal(240m, resultado);
    }

    // COMPUESTA (puente): no existe fila g→lb ni lb→g.
    // Camino: g→kg (inversa de kg→g) y luego kg→lb (directa).
    // El service debe componer: cantidad / 1000 * 2.2046
    // ⚠️ Necesitas agregar al catálogo la unidad lb (Id 7) y la fila kg→lb (factor 2.2046).
    // Usa Assert.Equal con 2 decimales: Assert.Equal(esperado, resultado, 2)
    // porque 1/3 de decimal no es exacto.
    [Fact]
    public void Convertir_GALb_PasaPorPuenteKg()
    {
        // TODO: Arrange — agrega lb (Id 7) y fila kg→lb al catálogo de CrearServicio()
        ConversionService servicio = CrearServicio();
        Unidad g = Unidad(2, "gramo");
        Unidad lb = Unidad(7, "libra");
        // TODO: Act — Convertir(500, g, lb) → esperado: 500/1000*2.2046 = 1.1023
        decimal resultado = servicio.Convertir(500, g, lb);
        // TODO: Assert — Assert.Equal(1.1023m, resultado, 4)
        Assert.Equal(1.1023m, resultado, 4);
    }

    // INCOMPATIBLE: g→ml no tiene camino (masa vs volumen, sin densidad).
    // La prueba PASA si el método lanza la excepción esperada.
    [Fact]
    public void Convertir_GAMl_Incompatible_LanzaExcepcion()
    {
        // TODO: Arrange — unidades g (Id 2) y ml (Id 4)
        ConversionService servicio = CrearServicio();
        Unidad g = Unidad(2, "gramo");
        Unidad ml = Unidad(4, "mililitro");
        // TODO: Act+Assert en uno:
        Assert.Throws<InvalidOperationException>(() => servicio.Convertir(100, g, ml));
        // Assert.Throws<InvalidOperationException>(() => servicio.Convertir(100, g, ml));
    }

    // ============================================================
    // [Fact] extra — validación fail-fast del constructor
    // ============================================================

    // Si una conversión viene con UnidadOrigen = null, el constructor
    // debe tronar de una (fail-fast), no esperar a mitad de cálculo.
    [Fact]
    public void Constructor_ConversionSinUnidadOrigen_LanzaExcepcion()
    {
        // TODO: crea una ConversionUnidad con UnidadOrigen = null y Factor = 1000.
        ConversionUnidad conversion = new ConversionUnidad
        {
            UnidadOrigen = null,
            UnidadOrigenId = 1,
            UnidadDestino = Unidad(2, "gramo"),
            UnidadDestinoId = 2,
            Factor = 1000m
        };

        // TODO: Assert — Assert.Throws<ArgumentException>(() => new ConversionService(...));
        Assert.Throws<ArgumentException>(() => new ConversionService(new List<ConversionUnidad> { conversion }));
    }
}

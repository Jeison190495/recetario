using Recetario.Core.Calculo;
namespace Recetario.Core.Tests;

/// <summary>
/// Pruebas del motor de fórmulas: vista pastelera (% del total),
/// vista panadera (% sobre el primer ingrediente) y escalado.
/// </summary>
public class ServicioFormulasTest
{
    [Fact]
    public void CalcularVistaPastelero_DosIngredientes_DevuelvePorcentajesDelTotal()
    {
        Unidad gramo = new Unidad { Id = 1, Nombre = "g" };
        Unidad kilo = new Unidad { Id = 2, Nombre = "kg" };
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
        Ingrediente clara = new Ingrediente { Id = 1, Nombre = "Clara" };
        Ingrediente azucar = new Ingrediente { Id = 2, Nombre = "Azúcar" };

        Fuente fuente = new Fuente
        {
            Ingredientes = new List<RecetaIngrediente>
            {
                new RecetaIngrediente
                {
                    Ingrediente = clara,
                    Cantidad = 100m,
                    Unidad = gramo,
                },
                new RecetaIngrediente
                {
                    Ingrediente = azucar,
                    Cantidad = 0.2m,
                    Unidad = kilo,
                },
            }
        };
        ServicioFormulas servicio = new ServicioFormulas(conversiones, gramo);
        // Assert: 
        //   - 2 renglones.
        //   - Renglón 1: Gramos = 100, Porcentaje = 33.33 (compara con Math.Round(..., 2) — recuerda el hallazgo de que los renglones viajan sin redondear).
        //   - Renglón 2: Gramos = 200, Porcentaje = 66.67.
        //   - Y el test de que la suma de % ≈ 100.
        List<RenglonFormula> resultados = servicio.CalcularVistaPastelero(fuente);
        Assert.Equal(2, resultados.Count);
        RenglonFormula renglon1 = resultados[0];
        Assert.Equal("Clara", renglon1.NombreIngrediente);
        Assert.Equal(100m, renglon1.Gramos);
        Assert.Equal(33.33m, Math.Round(renglon1.Porcentaje, 2));
        RenglonFormula renglon2 = resultados[1];
        Assert.Equal("Azúcar", renglon2.NombreIngrediente);
        Assert.Equal(200m, renglon2.Gramos);
        Assert.Equal(66.67m, Math.Round(renglon2.Porcentaje, 2));
        decimal sumaPorcentajes = resultados.Sum(r => r.Porcentaje);
        Assert.True(Math.Abs(sumaPorcentajes - 100m) < 0.01m, $"La suma de porcentajes debe ser aproximadamente 100, pero fue {sumaPorcentajes}");

    }

    [Fact]
    public void CalcularVistaPastelero_FuenteSinIngredientes_LanzaExcepcion()
    {
        Unidad gramo = new Unidad { Id = 1, Nombre = "g" };
        Unidad kilo = new Unidad { Id = 2, Nombre = "kg" };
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
        ServicioFormulas servicio = new ServicioFormulas(conversiones, gramo);
        Fuente fuente = new Fuente
        {
            Ingredientes = new List<RecetaIngrediente>()
        };
        Assert.Throws<ArgumentException>(() => servicio.CalcularVistaPastelero(fuente));

    }

    // ============================================================
    // VISTA PANADERA
    // ============================================================

    [Fact]
    public void CalcularVistaPanadero_PrimerIngredienteEsBase_Devuelve100YRelativos()
    {
        // Arrange: mismo merengue (clara 100 g + azúcar 0.2 kg = 200 g).
        // Base = la clara (primero) → clara 100%, azúcar 200%.
        Unidad gramo = new Unidad { Id = 1, Nombre = "g" };
        Unidad kilo = new Unidad { Id = 2, Nombre = "kg" };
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
        Ingrediente clara = new Ingrediente { Id = 1, Nombre = "Clara" };
        Ingrediente azucar = new Ingrediente { Id = 2, Nombre = "Azúcar" };

        Fuente fuente = new Fuente
        {
            Ingredientes = new List<RecetaIngrediente>
            {
                new RecetaIngrediente { Ingrediente = clara, Cantidad = 100m, Unidad = gramo },
                new RecetaIngrediente { Ingrediente = azucar, Cantidad = 0.2m, Unidad = kilo },
            }
        };
        ServicioFormulas servicio = new ServicioFormulas(conversiones, gramo);

        // Act
        List<RenglonFormula> resultados = servicio.CalcularVistaPanadero(fuente);

        // Assert
        Assert.Equal(2, resultados.Count);
        Assert.Equal(100m, resultados[0].Gramos);
        Assert.Equal(100m, resultados[0].Porcentaje);   // el base sale 100 por definición
        Assert.Equal(200m, resultados[1].Gramos);
        Assert.Equal(200m, resultados[1].Porcentaje);   // 200/100 × 100
    }

    [Fact]
    public void CalcularVistaPanadero_FuenteSinIngredientes_LanzaExcepcion()
    {
        Unidad gramo = new Unidad { Id = 1, Nombre = "g" };
        ConversionService conversiones = new([]);
        ServicioFormulas servicio = new ServicioFormulas(conversiones, gramo);
        Fuente fuente = new Fuente { Ingredientes = new List<RecetaIngrediente>() };

        Assert.Throws<ArgumentException>(() => servicio.CalcularVistaPanadero(fuente));
    }

    // ============================================================
    // ESCALADO
    // ============================================================

    [Fact]
    public void Escalar_RecetaDe300gA600g_DuplicaCadaIngrediente()
    {
        // Arrange: merengue de 300 g totales → escalar a 600 g (factor 2).
        Unidad gramo = new Unidad { Id = 1, Nombre = "g" };
        Unidad kilo = new Unidad { Id = 2, Nombre = "kg" };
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
        Ingrediente clara = new Ingrediente { Id = 1, Nombre = "Clara" };
        Ingrediente azucar = new Ingrediente { Id = 2, Nombre = "Azúcar" };

        Fuente fuente = new Fuente
        {
            Ingredientes = new List<RecetaIngrediente>
            {
                new RecetaIngrediente { Ingrediente = clara, Cantidad = 100m, Unidad = gramo },
                new RecetaIngrediente { Ingrediente = azucar, Cantidad = 0.2m, Unidad = kilo },
            }
        };
        ServicioFormulas servicio = new ServicioFormulas(conversiones, gramo);

        // Act
        List<RenglonFormula> resultados = servicio.Escalar(fuente, 600m);

        // Assert: cada ingrediente ×2, y el nuevo total da 600 g.
        Assert.Equal(2, resultados.Count);
        Assert.Equal(200m, resultados[0].Gramos);
        Assert.Equal(400m, resultados[1].Gramos);
        decimal nuevoTotal = resultados.Sum(r => r.Gramos);
        Assert.Equal(600m, nuevoTotal);
    }

    [Fact]
    public void Escalar_PesoObjetivoCero_LanzaExcepcion()
    {
        Unidad gramo = new Unidad { Id = 1, Nombre = "g" };
        ConversionService conversiones = new([]);
        ServicioFormulas servicio = new ServicioFormulas(conversiones, gramo);
        Ingrediente clara = new Ingrediente { Id = 1, Nombre = "Clara" };
        Fuente fuente = new Fuente
        {
            Ingredientes = new List<RecetaIngrediente>
            {
                new RecetaIngrediente { Ingrediente = clara, Cantidad = 100m, Unidad = gramo },
            }
        };

        Assert.Throws<ArgumentException>(() => servicio.Escalar(fuente, 0m));
    }
}

using Recetario.Core.Calculo;

namespace Recetario.Core.Tests.Calculo;

/// <summary>
/// Tests de ServicioPreciosInternet: parseo del JSON del proveedor y
/// cálculo del promedio convertido a la presentación del ingrediente.
/// No prueban HTTP (el proveedor real se prueba con la llave del usuario).
/// </summary>
public class ServicioPreciosInternetTests
{
    // ================================================================
    // ParsearReferencias
    // ================================================================

    [Fact]
    public void ParsearReferencias_JsonValido_ExtraeTodasLasReferencias()
    {
        string json = """
            [
              {"tienda":"D1","valor":2500,"cantidad":500,"unidad":"g","producto":"Harina D1 500g"},
              {"tienda":"Ara","valor":4800,"cantidad":1,"unidad":"kg","producto":"Harina Ara 1kg"}
            ]
            """;

        List<ReferenciaPrecioInternet> referencias = ServicioPreciosInternet.ParsearReferencias(json);

        Assert.Equal(2, referencias.Count);
        Assert.Equal("D1", referencias[0].Tienda);
        Assert.Equal(2500m, referencias[0].Valor);
        Assert.Equal(500m, referencias[0].Cantidad);
        Assert.Equal("g", referencias[0].Unidad);
        Assert.Equal("kg", referencias[1].Unidad);
    }

    [Fact]
    public void ParsearReferencias_JsonEnvueltoEnTexto_ExtraeElArray()
    {
        // Los modelos a veces responden con texto alrededor del JSON.
        string texto = "Aquí tienes los precios:\n```json\n" +
                       "[{\"tienda\":\"Éxito\",\"valor\":3000,\"cantidad\":500,\"unidad\":\"g\"}]" +
                       "\n```\nEspero te sirva.";

        List<ReferenciaPrecioInternet> referencias = ServicioPreciosInternet.ParsearReferencias(texto);

        Assert.Single(referencias);
        Assert.Equal("Éxito", referencias[0].Tienda);
        Assert.Equal(3000m, referencias[0].Valor);
    }

    [Fact]
    public void ParsearReferencias_TextoSinJson_DevuelveListaVacia()
    {
        List<ReferenciaPrecioInternet> referencias =
            ServicioPreciosInternet.ParsearReferencias("Lo siento, no encontré precios.");

        Assert.Empty(referencias);
    }

    [Fact]
    public void ParsearReferencias_ReferenciaSinValor_LaDescarta()
    {
        string json = """
            [
              {"tienda":"D1","valor":0,"cantidad":500,"unidad":"g"},
              {"tienda":"Ara","valor":3000,"cantidad":500,"unidad":"g"}
            ]
            """;

        List<ReferenciaPrecioInternet> referencias = ServicioPreciosInternet.ParsearReferencias(json);

        // Solo entra la referencia con valor > 0.
        Assert.Single(referencias);
        Assert.Equal("Ara", referencias[0].Tienda);
    }

    // ================================================================
    // CalcularPromedioConvertido
    // ================================================================

    [Fact]
    public void CalcularPromedio_MismaUnidad_PromediaDirecto()
    {
        List<ReferenciaPrecioInternet> referencias =
        [
            new() { Tienda = "D1", Valor = 2500, Cantidad = 500, Unidad = "g" },
            new() { Tienda = "Ara", Valor = 3000, Cantidad = 500, Unidad = "g" }
        ];

        decimal? promedio = ServicioPreciosInternet.CalcularPromedioConvertido(referencias, 500, "gr");

        // $2.500/500g = $5/g y $3.000/500g = $6/g → promedio $5,5/g → 500 g = $2.750.
        Assert.Equal(2750m, promedio);
    }

    [Fact]
    public void CalcularPromedio_ReferenciaEnKg_ConvierteAGramos()
    {
        // 1 kg a $6.000 → $6 por gramo → 500 g cuestan $3.000.
        List<ReferenciaPrecioInternet> referencias =
        [
            new() { Tienda = "Makro", Valor = 6000, Cantidad = 1, Unidad = "kg" }
        ];

        decimal? promedio = ServicioPreciosInternet.CalcularPromedioConvertido(referencias, 500, "gr");

        Assert.Equal(3000m, promedio);
    }

    [Fact]
    public void CalcularPromedio_UnidadNoConvertible_DevuelveNull()
    {
        // Referencia en "und" no se puede convertir a gramos.
        List<ReferenciaPrecioInternet> referencias =
        [
            new() { Tienda = "D1", Valor = 2000, Cantidad = 1, Unidad = "und" }
        ];

        decimal? promedio = ServicioPreciosInternet.CalcularPromedioConvertido(referencias, 500, "gr");

        Assert.Null(promedio);
    }

    [Fact]
    public void CalcularPromedio_SinReferencias_DevuelveNull()
    {
        decimal? promedio = ServicioPreciosInternet.CalcularPromedioConvertido([], 500, "g");

        Assert.Null(promedio);
    }

    [Fact]
    public void CalcularPromedio_CantidadPresentacionCero_DevuelveNull()
    {
        List<ReferenciaPrecioInternet> referencias =
        [
            new() { Tienda = "D1", Valor = 2500, Cantidad = 500, Unidad = "g" }
        ];

        decimal? promedio = ServicioPreciosInternet.CalcularPromedioConvertido(referencias, 0, "g");

        Assert.Null(promedio);
    }

    [Fact]
    public void CalcularPromedio_MezclaDeUnidades_PromediaConvertidas()
    {
        // 500 g a $2.500 ($5/g) y 1 kg a $7.000 ($7/g) → promedio $6/g → 500 g = $3.000.
        List<ReferenciaPrecioInternet> referencias =
        [
            new() { Tienda = "D1", Valor = 2500, Cantidad = 500, Unidad = "g" },
            new() { Tienda = "Ara", Valor = 7000, Cantidad = 1, Unidad = "kg" }
        ];

        decimal? promedio = ServicioPreciosInternet.CalcularPromedioConvertido(referencias, 500, "gr");

        Assert.Equal(3000m, promedio);
    }
}

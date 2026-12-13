using Recetario.Core;

namespace Recetario.Core.Tests.Entities;

/// <summary>
/// Pruebas de la entidad Receta: valores por defecto y navegaciones.
/// </summary>
public class RecetaTests
{
    [Fact]
    public void Receta_Nueva_TieneColeccionesInicializadas()
    {
        var receta = new Receta();

        Assert.NotNull(receta.Fuentes);
        Assert.NotNull(receta.Procesos);
        Assert.NotNull(receta.Costos);
        Assert.Empty(receta.Fuentes);
        Assert.Empty(receta.Procesos);
        Assert.Empty(receta.Costos);
    }

    [Fact]
    public void Receta_Nueva_NoRequiereEmpaque()
    {
        var receta = new Receta();

        Assert.False(receta.RequiereEmpaque);
        Assert.Null(receta.CostoEmpaque);
    }

    [Fact]
    public void Receta_Nueva_DescripcionEsOpcional()
    {
        var receta = new Receta();

        Assert.Null(receta.Descripcion);
    }

    [Fact]
    public void Receta_ConFuente_NavegacionFunciona()
    {
        var receta = new Receta { Nombre = "Brownies" };
        var fuente = new Fuente
        {
            Nombre = "Tía Mary",
            TipoOrigen = "Propia",
            Receta = receta,
        };

        receta.Fuentes.Add(fuente);

        Assert.Single(receta.Fuentes);
        Assert.Equal("Brownies", fuente.Receta?.Nombre);
    }
}

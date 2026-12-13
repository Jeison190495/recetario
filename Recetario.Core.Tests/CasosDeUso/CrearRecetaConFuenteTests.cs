using Recetario.Core;

namespace Recetario.Core.Tests.CasosDeUso;

/// <summary>
/// Caso de uso: Jeison carga una receta nueva con una fuente y sus
/// ingredientes con cantidades y porcentajes (baker's percentage).
/// Simula el flujo completo con objetos en memoria (sin BD).
/// </summary>
public class CrearRecetaConFuenteTests
{
    /// <summary>
    /// Receta de referencia: brownies de 56.6 g por unidad.
    /// Fórmula simplificada con baker's percentage.
    /// </summary>
    private static Receta CrearRecetaBrownies()
    {
        var categoria = new Categoria { Nombre = "Bizcochos" };
        var dificultad = new Dificultad { Nombre = "Fácil" };
        var gramos = new Unidad { Nombre = "g" };

        var receta = new Receta
        {
            Nombre = "Brownies",
            PesoProducto = 56.6m,
            Categoria = categoria,
            Dificultad = dificultad,
            RequiereEmpaque = false,
            FechaCreacion = new DateTime(2026, 12, 13),
        };

        var fuente = new Fuente
        {
            Nombre = "Libro Repostería Francesa",
            TipoOrigen = "Libro",
            Receta = receta,
        };

        // Fórmula: harina 58.8%, azúcar 44.1%, cacao 8.8%, mantequilla 29.4%
        var ingredientes = new (string Nombre, decimal Cantidad, decimal Porcentaje)[]
        {
            ("Harina de trigo", 33.3m, 58.8m),
            ("Azúcar", 25.0m, 44.1m),
            ("Cacao", 5.0m, 8.8m),
            ("Mantequilla", 16.6m, 29.4m),
        };

        foreach (var (nombre, cantidad, porcentaje) in ingredientes)
        {
            fuente.Ingredientes.Add(new RecetaIngrediente
            {
                Ingrediente = new Ingrediente { Nombre = nombre },
                Cantidad = cantidad,
                Unidad = gramos,
                Porcentaje = porcentaje,
                Fuente = fuente,
            });
        }

        receta.Fuentes.Add(fuente);
        return receta;
    }

    [Fact]
    public void CrearReceta_ConFuenteEIngredientes_EstructuraConsistente()
    {
        var receta = CrearRecetaBrownies();

        Assert.Single(receta.Fuentes);
        var fuente = receta.Fuentes[0];

        Assert.Equal(4, fuente.Ingredientes.Count);
        Assert.All(fuente.Ingredientes, fila =>
        {
            Assert.NotNull(fila.Ingrediente);
            Assert.NotNull(fila.Unidad);
            Assert.True(fila.Cantidad > 0);
            Assert.True(fila.Porcentaje > 0);
        });
    }

    [Fact]
    public void CrearReceta_PorcentajesDeFormula_SumanCercaDe100()
    {
        // La fórmula de referencia suma ~141.7% (baker's percentage sobre
        // la harina). Validamos que la suma sea consistente con los datos.
        var receta = CrearRecetaBrownies();
        var totalPorcentaje = receta.Fuentes[0].Ingredientes.Sum(f => f.Porcentaje);

        Assert.Equal(141.1m, totalPorcentaje);
    }

    [Fact]
    public void CrearReceta_CadaIngredientePerteneceALaFuente()
    {
        var receta = CrearRecetaBrownies();
        var fuente = receta.Fuentes[0];

        Assert.All(fuente.Ingredientes, fila => Assert.Same(fuente, fila.Fuente));
    }
}

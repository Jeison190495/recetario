using Recetario.Core;

namespace Recetario.Core.Tests.Entities;

/// <summary>
/// Pruebas de la tabla puente RecetaIngrediente: una fila por ingrediente,
/// con una sola cantidad (regla del modelo — sin listas paralelas).
/// </summary>
public class RecetaIngredienteTests
{
    [Fact]
    public void RecetaIngrediente_Nuevo_TieneUnaSolaCantidad()
    {
        var fila = new RecetaIngrediente();

        Assert.Equal(0m, fila.Cantidad);
        Assert.Equal(0m, fila.Porcentaje);
    }

    [Fact]
    public void RecetaIngrediente_ConDatos_MapeaCorrectamente()
    {
        var harina = new Ingrediente
        {
            Nombre = "Harina de trigo",
            Presentacion = "paquete 500 g",
            ValorPresentacion = 2500m,
        };
        var gramos = new Unidad { Nombre = "g" };

        var fila = new RecetaIngrediente
        {
            Ingrediente = harina,
            Cantidad = 300m,
            Unidad = gramos,
            Porcentaje = 58.8m,
        };

        Assert.Equal("Harina de trigo", fila.Ingrediente?.Nombre);
        Assert.Equal(300m, fila.Cantidad);
        Assert.Equal("g", fila.Unidad?.Nombre);
        Assert.Equal(58.8m, fila.Porcentaje);
    }
}

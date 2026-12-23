using Microsoft.EntityFrameworkCore;
using Recetario.Core;
using Recetario.Infrastructure;

namespace Recetario.App.Servicios;

/// <summary>
/// Catálogos de solo lectura para llenar los desplegables (Pickers)
/// de las pantallas: ingredientes, unidades, categorías, dificultades y empaques.
/// </summary>
public class ServicioCatalogos(RecetarioDbContext db)
{
    public List<Ingrediente> ListarIngredientes() =>
        [.. db.Ingredientes.OrderBy(i => i.Nombre)];

    public List<Unidad> ListarUnidades() =>
        [.. db.UnidadesMedida.OrderBy(u => u.Nombre)];

    public List<Categoria> ListarCategorias() =>
        [.. db.Categorias.OrderBy(c => c.Nombre)];

    public List<Dificultad> ListarDificultades() =>
        [.. db.Dificultades.OrderBy(d => d.Id)];

    public List<Empaque> ListarEmpaques() =>
        [.. db.Empaques.OrderBy(e => e.Nombre)];
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Recetario.Core;
using Recetario.Infrastructure;

namespace Recetario.App.Servicios;

/// <summary>
/// Resultado de una operación de guardado: true = ok, false = hay errores
/// para mostrar al usuario (en español, listos para la UI).
/// </summary>
public class ResultadoOperacion
{
    public bool Exito { get; init; }
    public List<string> Errores { get; init; } = [];

    public static ResultadoOperacion Ok() => new() { Exito = true };
    public static ResultadoOperacion Fallo(params string[] errores) =>
        new() { Exito = false, Errores = [.. errores] };
}

/// <summary>
/// CRUD de recetas con EF Core. Toda escritura (crear/editar/borrar)
/// va en UNA transacción: la receta, sus fuentes, ingredientes y pasos
/// se guardan juntos o no se guarda nada.
/// </summary>
public class ServicioRecetas(RecetarioDbContext db)
{
    // ============================================================
    // LECTURAS
    // ============================================================

    /// <summary>Listado para la pantalla principal (con categoría para el badge).</summary>
    public List<Receta> ListarRecetas(string? textoBusqueda = null)
    {
        var consulta = db.Recetas
            .AsNoTracking()
            .Include(r => r.Categoria)
            .AsQueryable(); // no necesitamos que EF haga seguimiento de cambios, solo lectura

        if (!string.IsNullOrWhiteSpace(textoBusqueda))
            consulta = consulta.Where(r => r.Nombre.ToLower().Contains(textoBusqueda.ToLower()));

        return [.. consulta.OrderBy(r => r.Nombre)];
    }

    /// <summary>Receta completa para el detalle: categoría, dificultad, fuentes con ingredientes y pasos.</summary>
    public Receta? ObtenerPorId(int id)
    {
        return db.Recetas
            .AsNoTracking()
            .Include(r => r.Categoria)
            .Include(r => r.Dificultad)
            .Include(r => r.Empaque)
            .Include(r => r.Fuentes).ThenInclude(f => f.Ingredientes).ThenInclude(ri => ri.Ingrediente)
            .Include(r => r.Fuentes).ThenInclude(f => f.Ingredientes).ThenInclude(ri => ri.Unidad)
            .Include(r => r.Procesos.OrderBy(p => p.Orden))
            .FirstOrDefault(r => r.Id == id);
    }

    // ============================================================
    // ESCRITURAS (transaccionales)
    // ============================================================

    /// <summary>
    /// Crea una receta nueva con sus fuentes, ingredientes y pasos.
    /// Valida antes de tocar la BD; si algo falla, no se guarda nada.
    /// </summary>
    public ResultadoOperacion Crear(Receta receta)
    {
        var errores = Validar(receta);
        if (errores.Count > 0)
            return ResultadoOperacion.Fallo([.. errores]);

        using var transaccion = db.Database.BeginTransaction();
        try
        {
            receta.FechaCreacion = DateTime.Now;
            db.Recetas.Add(receta);
            db.SaveChanges();

            transaccion.Commit();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException)
        {
            transaccion.Rollback();
            return ResultadoOperacion.Fallo("No se pudo guardar la receta. Revisa que los datos sean válidos.");
        }
    }

    /// <summary>
    /// Edita los datos "de cabecera" de la receta (nombre, descripción, peso,
    /// categoría, dificultad, empaque). Los ingredientes y pasos se editan
    /// por su lado (agregar/quitar filas), no aquí.
    /// </summary>
    public ResultadoOperacion Editar(Receta receta)
    {
        var errores = Validar(receta);
        if (errores.Count > 0)
            return ResultadoOperacion.Fallo([.. errores]);

        var recetaExistente = db.Recetas.Find(receta.Id);
        if (recetaExistente is null)
            return ResultadoOperacion.Fallo("La receta ya no existe en la base de datos.");

        recetaExistente.Nombre = receta.Nombre;
        recetaExistente.Descripcion = receta.Descripcion;
        recetaExistente.PesoProducto = receta.PesoProducto;
        recetaExistente.CategoriaId = receta.CategoriaId;
        recetaExistente.DificultadId = receta.DificultadId;
        recetaExistente.EmpaqueId = receta.EmpaqueId;

        try
        {
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException)
        {
            return ResultadoOperacion.Fallo("No se pudo actualizar la receta.");
        }
    }

    /// <summary>Borra la receta y (por cascade en BD) sus fuentes, ingredientes y pasos.</summary>
    public ResultadoOperacion Eliminar(int id)
    {
        var receta = db.Recetas.Find(id);
        if (receta is null)
            return ResultadoOperacion.Fallo("La receta ya no existe.");

        try
        {
            db.Recetas.Remove(receta);
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException)
        {
            return ResultadoOperacion.Fallo("No se pudo eliminar la receta.");
        }
    }

    // ============================================================
    // VALIDACIÓN (mensajes en español, listos para la UI)
    // ============================================================

    private static List<string> Validar(Receta receta)
    {
        var errores = new List<string>();

        if (string.IsNullOrWhiteSpace(receta.Nombre))
            errores.Add("El nombre de la receta es obligatorio.");

        if (receta.PesoProducto <= 0)
            errores.Add("El peso del producto debe ser mayor a 0 gramos.");

        if (receta.CategoriaId <= 0)
            errores.Add("Debes elegir una categoría.");

        if (receta.DificultadId <= 0)
            errores.Add("Debes elegir la dificultad.");

        return errores;
    }
}

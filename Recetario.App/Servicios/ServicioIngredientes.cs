using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Recetario.Core;
using Recetario.Infrastructure;

namespace Recetario.App.Servicios;

/// <summary>
/// CRUD de ingredientes + búsqueda por nombre. Mismo patrón que ServicioRecetas:
/// validaciones fail-fast, ResultadoOperacion como respuesta, y captura de
/// DbUpdateException para errores de BD (ej. ingrediente usado por una receta).
/// </summary>
public class ServicioIngredientes(RecetarioDbContext db)
{
    /// <summary>
    /// Lista los ingredientes ordenados por nombre. Si textoBusqueda viene
    /// con algo, filtra los que lo contengan (insensible a mayúsculas).
    /// </summary>
    public List<Ingrediente> Listar(string? textoBusqueda = null)
    {
        IQueryable<Ingrediente> consulta = db.Ingredientes
            .Include(i => i.UnidadPresentacion)
            .OrderBy(i => i.Nombre)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(textoBusqueda))
        {
            string texto = textoBusqueda.Trim().ToLower();
            consulta = consulta.Where(i => i.Nombre.ToLower().Contains(texto));
        }

        return [.. consulta];
    }

    /// <summary>Obtiene un ingrediente por Id (null si no existe).</summary>
    public Ingrediente? ObtenerPorId(int id)
    {
        return db.Ingredientes
            .Include(i => i.UnidadPresentacion)
            .AsNoTracking()
            .FirstOrDefault(i => i.Id == id);
    }

    public ResultadoOperacion Crear(Ingrediente ingrediente)
    {
        List<string> errores = Validar(ingrediente);
        if (errores.Count > 0)
            return ResultadoOperacion.Fallo([.. errores]);

        try
        {
            DesadjuntarDuplicado(ingrediente.Id);
            db.Ingredientes.Add(ingrediente);
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException ex)
        {
            Debug.WriteLine($"Error de BD al crear ingrediente: {ex.Message}");
            return ResultadoOperacion.Fallo("Error de base de datos al guardar el ingrediente.");
        }
    }

    public ResultadoOperacion Editar(Ingrediente ingrediente)
    {
        List<string> errores = Validar(ingrediente);
        if (errores.Count > 0)
            return ResultadoOperacion.Fallo([.. errores]);

        try
        {
            DesadjuntarDuplicado(ingrediente.Id);
            db.Ingredientes.Update(ingrediente);
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException ex)
        {
            Debug.WriteLine($"Error de BD al editar ingrediente: {ex.Message}");
            return ResultadoOperacion.Fallo("Error de base de datos al guardar el ingrediente.");
        }
    }

    public ResultadoOperacion Eliminar(int id)
    {
        try
        {
            Ingrediente? ingrediente = db.Ingredientes.Find(id);
            if (ingrediente == null)
                return ResultadoOperacion.Fallo("El ingrediente no existe.");

            db.Ingredientes.Remove(ingrediente);
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException ex)
        {
            // Caso típico: el ingrediente está usado en alguna receta
            // (FK RecetasIngredientes) → SQLite rechaza el borrado.
            Debug.WriteLine($"Error de BD al eliminar ingrediente: {ex.Message}");
            return ResultadoOperacion.Fallo(
                "No se puede eliminar: el ingrediente está siendo usado por una o más recetas.");
        }
    }

    /// <summary>
    /// El DbContext es singleton (vida larga): si el ingrediente quedó trackeado
    /// por una consulta anterior (ej. al crear una receta), Update/Add revienta
    /// con "instance with the same key value is already being tracked".
    /// Desadjunta la instancia vieja para que la nueva se pueda guardar.
    /// </summary>
    private void DesadjuntarDuplicado(int id)
    {
        Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Ingrediente>? entry =
            db.ChangeTracker.Entries<Ingrediente>()
                .FirstOrDefault(e => e.Entity.Id == id);
        if (entry != null)
        {
            db.Entry(entry.Entity).State = EntityState.Detached;
        }
    }

    /// <summary>
    /// Validaciones de negocio (mismo espíritu que ServicioRecetas.Validar):
    /// devuelve la lista de errores; vacía = todo bien.
    /// </summary>
    private static List<string> Validar(Ingrediente ingrediente)
    {
        List<string> errores = new List<string>();

        if (ingrediente == null)
        {
            errores.Add("El ingrediente no puede ser nulo.");
            return errores;
        }

        if (string.IsNullOrWhiteSpace(ingrediente.Nombre))
            errores.Add("El nombre del ingrediente es obligatorio.");
        else if (ingrediente.Nombre.Length > 100)
            errores.Add("El nombre del ingrediente no puede superar 100 caracteres.");

        if (ingrediente.CantidadPresentacion <= 0)
            errores.Add("La cantidad de la presentación debe ser mayor que cero.");

        if (ingrediente.UnidadPresentacionId <= 0)
            errores.Add("Debe seleccionar la unidad de la presentación.");

        if (ingrediente.ValorPresentacion < 0)
            errores.Add("El precio de la presentación no puede ser negativo.");

        return errores;
    }
}

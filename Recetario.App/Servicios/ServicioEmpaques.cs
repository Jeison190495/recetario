using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Recetario.Core;
using Recetario.Infrastructure;

namespace Recetario.App.Servicios;

/// <summary>
/// CRUD del catálogo de empaques (caja de 6, caja de 12, bolsa individual...).
/// Mismo patrón que ServicioIngredientes: validaciones fail-fast,
/// ResultadoOperacion como respuesta, y captura de DbUpdateException para
/// errores de BD (ej. empaque usado por una receta).
/// </summary>
public class ServicioEmpaques(RecetarioDbContext db)
{
    /// <summary>Lista los empaques ordenados por nombre.</summary>
    public List<Empaque> Listar()
    {
        return [.. db.Empaques
            .OrderBy(e => e.Nombre)
            .AsNoTracking()];
    }

    /// <summary>Obtiene un empaque por Id (null si no existe).</summary>
    public Empaque? ObtenerPorId(int id)
    {
        return db.Empaques
            .AsNoTracking()
            .FirstOrDefault(e => e.Id == id);
    }

    public ResultadoOperacion Crear(Empaque empaque)
    {
        List<string> errores = Validar(empaque);
        if (errores.Count > 0)
            return ResultadoOperacion.Fallo([.. errores]);

        try
        {
            DesadjuntarDuplicado(empaque.Id);
            db.Empaques.Add(empaque);
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException ex)
        {
            Debug.WriteLine($"Error de BD al crear empaque: {ex.Message}");
            return ResultadoOperacion.Fallo("Error de base de datos al guardar el empaque.");
        }
    }

    public ResultadoOperacion Editar(Empaque empaque)
    {
        List<string> errores = Validar(empaque);
        if (errores.Count > 0)
            return ResultadoOperacion.Fallo([.. errores]);

        try
        {
            DesadjuntarDuplicado(empaque.Id);
            db.Empaques.Update(empaque);
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException ex)
        {
            Debug.WriteLine($"Error de BD al editar empaque: {ex.Message}");
            return ResultadoOperacion.Fallo("Error de base de datos al guardar el empaque.");
        }
    }

    public ResultadoOperacion Eliminar(int id)
    {
        try
        {
            Empaque? empaque = db.Empaques.Find(id);
            if (empaque == null)
                return ResultadoOperacion.Fallo("El empaque no existe.");

            db.Empaques.Remove(empaque);
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException ex)
        {
            // Caso típico: alguna receta referencia este empaque (FK
            // Recetas.EmpaqueId) → SQLite rechaza el borrado.
            Debug.WriteLine($"Error de BD al eliminar empaque: {ex.Message}");
            return ResultadoOperacion.Fallo(
                "No se puede eliminar: el empaque está siendo usado por una o más recetas.");
        }
    }

    /// <summary>
    /// El DbContext es singleton (vida larga): si el empaque quedó trackeado
    /// por una consulta anterior, Update/Add revienta con "instance with the
    /// same key value is already being tracked". Desadjunta la instancia vieja.
    /// </summary>
    private void DesadjuntarDuplicado(int id)
    {
        Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Empaque>? entry =
            db.ChangeTracker.Entries<Empaque>()
                .FirstOrDefault(e => e.Entity.Id == id);
        if (entry != null)
        {
            db.Entry(entry.Entity).State = EntityState.Detached;
        }
    }

    /// <summary>
    /// Validaciones de negocio: devuelve la lista de errores; vacía = todo bien.
    /// </summary>
    private static List<string> Validar(Empaque empaque)
    {
        List<string> errores = new List<string>();

        if (empaque == null)
        {
            errores.Add("El empaque no puede ser nulo.");
            return errores;
        }

        if (string.IsNullOrWhiteSpace(empaque.Nombre))
            errores.Add("El nombre del empaque es obligatorio.");
        else if (empaque.Nombre.Length > 100)
            errores.Add("El nombre del empaque no puede superar 100 caracteres.");

        if (empaque.UnidadesPorEmpaque <= 0)
            errores.Add("Las unidades por empaque deben ser mayores que cero.");

        if (empaque.Costo < 0)
            errores.Add("El costo del empaque no puede ser negativo.");

        if (empaque.PorcentajeManejo < 0)
            errores.Add("El porcentaje de manejo no puede ser negativo.");

        return errores;
    }
}

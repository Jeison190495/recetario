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
/// <summary>
/// Resumen de una fuente para la pantalla de fuentes: nombre, tipo y
/// cuántas recetas la usan (una fuente puede repetirse en varias recetas).
/// </summary>
public class FuenteResumen
{
    public string Nombre { get; set; } = string.Empty;
    public string TipoOrigen { get; set; } = string.Empty;
    public string? Url { get; set; }
    public int CantidadRecetas { get; set; }
}

public class ServicioRecetas(RecetarioDbContext db)
{
    // ============================================================
    // LECTURAS
    // ============================================================

    /// <summary>Listado para la pantalla principal (con categoría para el badge).</summary>
    /// <param name="textoBusqueda">Filtra por nombre (búsqueda de la pantalla).</param>
    /// <param name="nombreFuente">Si viene, solo recetas que tengan una fuente con ese nombre.</param>
    /// <param name="categoriaId">Si viene (>0), solo recetas de esa categoría.</param>
    /// <param name="dificultadId">Si viene (>0), solo recetas de esa dificultad.</param>
    public List<Receta> ListarRecetas(string? textoBusqueda = null, string? nombreFuente = null,
        int? categoriaId = null, int? dificultadId = null)
    {
        var consulta = db.Recetas
            .AsNoTracking()
            .Include(r => r.Categoria)
            .AsQueryable(); // no necesitamos que EF haga seguimiento de cambios, solo lectura

        if (!string.IsNullOrWhiteSpace(textoBusqueda))
            consulta = consulta.Where(r => r.Nombre.ToLower().Contains(textoBusqueda.ToLower()));

        if (!string.IsNullOrWhiteSpace(nombreFuente))
        {
            // ToLower() sí se traduce a SQL (ToLowerInvariant NO → error LINQ en runtime).
            string nombreBuscado = nombreFuente.Trim().ToLower();
            consulta = consulta.Where(r => r.Fuentes.Any(f => f.Nombre.ToLower() == nombreBuscado));
        }

        if (categoriaId is > 0)
            consulta = consulta.Where(r => r.CategoriaId == categoriaId);

        if (dificultadId is > 0)
            consulta = consulta.Where(r => r.DificultadId == dificultadId);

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
            // La calculadora de costos necesita la presentación del ingrediente
            // (cantidad + unidad) para sacar el costo por gramo; sin este Include
            // UnidadPresentacion llega null y Convertir revienta con NRE.
            .Include(r => r.Fuentes).ThenInclude(f => f.Ingredientes).ThenInclude(ri => ri.Ingrediente!).ThenInclude(i => i.UnidadPresentacion)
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
    // CONTENIDO DE LA RECETA: fuentes, ingredientes y pasos
    // (ediciones inmediatas: cada llamada guarda al instante)
    // ============================================================

    /// <summary>
    /// Todas las fuentes registradas en la BD, con cuántas recetas las usan.
    /// </summary>
    public List<FuenteResumen> ListarFuentes()
    {
        return db.Fuentes
            .Include(f => f.Receta)
            .AsNoTracking()
            .ToList()
            .GroupBy(f => f.Nombre.Trim().ToLowerInvariant())
            .Select(grupo => new FuenteResumen
            {
                Nombre = grupo.First().Nombre,
                TipoOrigen = grupo.First().TipoOrigen,
                Url = grupo.First().Url,
                CantidadRecetas = grupo.Select(f => f.RecetaId).Distinct().Count()
            })
            .OrderBy(f => f.Nombre)
            .ToList();
    }

    /// <summary>Crea una fuente (origen de la receta) para la receta indicada.</summary>
    public ResultadoOperacion AgregarFuente(int recetaId, string nombre, string tipoOrigen, string? url)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            return ResultadoOperacion.Fallo("El nombre de la fuente es obligatorio (ej. 'Libro X', 'Tía Mary').");

        if (string.IsNullOrWhiteSpace(tipoOrigen))
            return ResultadoOperacion.Fallo("Debes elegir el tipo de origen (Libro, Internet, Propia, Regalo).");

        Receta? receta = db.Recetas.Find(recetaId);
        if (receta is null)
            return ResultadoOperacion.Fallo("La receta ya no existe.");

        db.Fuentes.Add(new Fuente
        {
            RecetaId = recetaId,
            Nombre = nombre.Trim(),
            TipoOrigen = tipoOrigen.Trim(),
            Url = string.IsNullOrWhiteSpace(url) ? null : url.Trim()
        });

        try
        {
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException)
        {
            return ResultadoOperacion.Fallo("No se pudo guardar la fuente.");
        }
    }

    /// <summary>Borra una fuente y (por cascade) sus ingredientes.</summary>
    public ResultadoOperacion EliminarFuente(int fuenteId)
    {
        Fuente? fuente = db.Fuentes.Find(fuenteId);
        if (fuente is null)
            return ResultadoOperacion.Fallo("La fuente ya no existe.");

        try
        {
            db.Fuentes.Remove(fuente);
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException)
        {
            return ResultadoOperacion.Fallo("No se pudo eliminar la fuente.");
        }
    }

    /// <summary>
    /// Agrega un ingrediente a una fuente (cantidad + unidad + ingrediente del catálogo).
    /// </summary>
    public ResultadoOperacion AgregarIngredienteAFuente(int fuenteId, int ingredienteId, decimal cantidad, int unidadId)
    {
        if (cantidad <= 0)
            return ResultadoOperacion.Fallo("La cantidad debe ser mayor que cero.");

        Fuente? fuente = db.Fuentes.Find(fuenteId);
        if (fuente is null)
            return ResultadoOperacion.Fallo("La fuente ya no existe.");

        Ingrediente? ingrediente = db.Ingredientes.Find(ingredienteId);
        if (ingrediente is null)
            return ResultadoOperacion.Fallo("El ingrediente no existe en el catálogo.");

        Unidad? unidad = db.UnidadesMedida.Find(unidadId);
        if (unidad is null)
            return ResultadoOperacion.Fallo("La unidad no existe en el catálogo.");

        db.RecetasIngredientes.Add(new RecetaIngrediente
        {
            FuenteId = fuenteId,
            IngredienteId = ingredienteId,
            Cantidad = cantidad,
            UnidadId = unidadId
        });

        try
        {
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException)
        {
            return ResultadoOperacion.Fallo("No se pudo agregar el ingrediente.");
        }
    }

    /// <summary>Quita un renglón de ingrediente de la fuente.</summary>
    public ResultadoOperacion EliminarIngredienteDeFuente(int recetaIngredienteId)
    {
        RecetaIngrediente? renglon = db.RecetasIngredientes.Find(recetaIngredienteId);
        if (renglon is null)
            return ResultadoOperacion.Fallo("El ingrediente ya no está en la receta.");

        try
        {
            db.RecetasIngredientes.Remove(renglon);
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException)
        {
            return ResultadoOperacion.Fallo("No se pudo quitar el ingrediente.");
        }
    }

    /// <summary>Agrega un paso al final de la receta (Orden = último + 1).</summary>
    public ResultadoOperacion AgregarProceso(int recetaId, string descripcion)
    {
        if (string.IsNullOrWhiteSpace(descripcion))
            return ResultadoOperacion.Fallo("El paso no puede quedar vacío.");

        Receta? receta = db.Recetas.Find(recetaId);
        if (receta is null)
            return ResultadoOperacion.Fallo("La receta ya no existe.");

        // El nuevo paso va al final: último Orden + 1 (0 si es el primero).
        int ultimoOrden = db.Procesos
            .Where(p => p.RecetaId == recetaId)
            .Select(p => (int?)p.Orden)
            .Max() ?? 0;

        db.Procesos.Add(new Proceso
        {
            RecetaId = recetaId,
            Orden = ultimoOrden + 1,
            Descripcion = descripcion.Trim()
        });

        try
        {
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException)
        {
            return ResultadoOperacion.Fallo("No se pudo guardar el paso.");
        }
    }

    /// <summary>Edita el texto de un paso existente.</summary>
    public ResultadoOperacion EditarProceso(int procesoId, string descripcion)
    {
        if (string.IsNullOrWhiteSpace(descripcion))
            return ResultadoOperacion.Fallo("El paso no puede quedar vacío.");

        Proceso? proceso = db.Procesos.Find(procesoId);
        if (proceso is null)
            return ResultadoOperacion.Fallo("El paso ya no existe.");

        proceso.Descripcion = descripcion.Trim();

        try
        {
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException)
        {
            return ResultadoOperacion.Fallo("No se pudo actualizar el paso.");
        }
    }

    /// <summary>Borra un paso. Los demás conservan su Orden (solo queda un hueco, no afecta el orden de lectura).</summary>
    public ResultadoOperacion EliminarProceso(int procesoId)
    {
        Proceso? proceso = db.Procesos.Find(procesoId);
        if (proceso is null)
            return ResultadoOperacion.Fallo("El paso ya no existe.");

        try
        {
            db.Procesos.Remove(proceso);
            db.SaveChanges();
            return ResultadoOperacion.Ok();
        }
        catch (DbUpdateException)
        {
            return ResultadoOperacion.Fallo("No se pudo eliminar el paso.");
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

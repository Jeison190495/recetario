using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Recetario.Infrastructure;

/// <summary>
/// Fábrica de RUNTIME (a diferencia de RecetarioDbContextFactory, que es de
/// diseño para dotnet ef). Crea DbContexts con la ruta REAL de la app MAUI.
///
/// ¿Para qué sirve? ViewModels que necesitan su propio DbContext (ej. la
/// calculadora de costos lee el catálogo de conversiones) la piden por DI
/// y obtienen contextos que apuntan a la BD correcta.
/// </summary>
public class RecetarioDbContextOptionsFactory
{
    private readonly string dbPath;

    public RecetarioDbContextOptionsFactory(string dbPath)
    {
        this.dbPath = dbPath;
    }

    /// <summary>Crea un DbContext apuntando a la BD real de la app.</summary>
    public RecetarioDbContext CreateDbContext()
    {
        DbContextOptionsBuilder<RecetarioDbContext> optionsBuilder = new DbContextOptionsBuilder<RecetarioDbContext>();
        optionsBuilder.UseSqlite($"Data Source={dbPath}");
        return new RecetarioDbContext(optionsBuilder.Options);
    }
}

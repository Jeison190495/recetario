using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Recetario.Infrastructure;

/// <summary>
/// Fábrica de tiempo de DISEÑO (design-time factory).
///
/// ¿Por qué existe? El tool `dotnet ef` necesita instanciar el DbContext
/// para "leer" el modelo y generar la migración, pero eso pasa FUERA de la
/// app MAUI (sin contenedor de dependencias). Tu constructor exige
/// DbContextOptions, que nadie le puede dar en ese contexto.
///
/// Esta clase le enseña a `dotnet ef` a construir el DbContext por su cuenta.
/// SOLO se usa en tiempo de diseño (generar migraciones); la app en el
/// dispositivo sigue usando la ruta real de MAUI que registramos en MauiProgram.
///
/// La ruta de abajo es irrelevante en producción: es solo para que el tool
/// pueda crear una instancia y examinar el modelo.
/// </summary>
public class RecetarioDbContextFactory : IDesignTimeDbContextFactory<RecetarioDbContext>
{
    public RecetarioDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<RecetarioDbContext>();
        optionsBuilder.UseSqlite("Data Source=recetario.db");

        return new RecetarioDbContext(optionsBuilder.Options);
    }
}

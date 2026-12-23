using Microsoft.EntityFrameworkCore;
using Recetario.Core;

namespace Recetario.Infrastructure;

public class RecetarioDbContext : DbContext
{
    // 1. Constructor que recibe DbContextOptions<RecetarioDbContext>
    public RecetarioDbContext(DbContextOptions<RecetarioDbContext> options) : base(options)
    {
    }

    // 2. Un DbSet<T> público por cada entidad (las 11)
    public DbSet<Receta> Recetas => Set<Receta>();
    public DbSet<RecetaIngrediente> RecetasIngredientes => Set<RecetaIngrediente>();
    public DbSet<Ingrediente> Ingredientes => Set<Ingrediente>();
    public DbSet<Fuente> Fuentes => Set<Fuente>();
    public DbSet<Proceso> Procesos => Set<Proceso>();
    public DbSet<Costo> Costos => Set<Costo>();
    public DbSet<ConceptoCosto> ConceptosCostos => Set<ConceptoCosto>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Dificultad> Dificultades => Set<Dificultad>();
    public DbSet<Unidad> UnidadesMedida => Set<Unidad>();
    public DbSet<ConversionUnidad> ConversionesUnidad => Set<ConversionUnidad>();
    public DbSet<Empaque> Empaques => Set<Empaque>();
    public DbSet<PrecioReferencia> PreciosReferencia => Set<PrecioReferencia>();


    // 3. Override de OnModelCreating(ModelBuilder) para la configuración
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ============================================================
        // PRECISIÓN DE DECIMALES
        //
        // Sin esto, EF deja que el proveedor de BD decida cómo guardar
        // los decimal. En SQLite no importa (los guarda como TEXT), pero
        // si mañana cambiamos a otro proveedor (SQL Server, PostgreSQL)
        // aplicaría defaults que pueden truncar valores. Declararlo
        // documenta la intención: máximo 2 decimales.
        // ============================================================
        modelBuilder.Entity<Receta>().Property(r => r.PesoProducto).HasPrecision(18, 2);
        modelBuilder.Entity<Empaque>().Property(e => e.Costo).HasPrecision(18, 2);
        modelBuilder.Entity<Empaque>().Property(e => e.PorcentajeManejo).HasPrecision(18, 2);
        modelBuilder.Entity<ConversionUnidad>().Property(cu => cu.Factor).HasPrecision(18, 2);
        modelBuilder.Entity<Ingrediente>().Property(i => i.ValorPresentacion).HasPrecision(18, 2);
        modelBuilder.Entity<Ingrediente>().Property(i => i.CantidadPresentacion).HasPrecision(18, 2);
        modelBuilder.Entity<ConceptoCosto>().Property(cc => cc.Cantidad).HasPrecision(18, 2);
        modelBuilder.Entity<RecetaIngrediente>().Property(ri => ri.Cantidad).HasPrecision(18, 2);
        modelBuilder.Entity<RecetaIngrediente>().Property(ri => ri.Porcentaje).HasPrecision(18, 2);
        modelBuilder.Entity<PrecioReferencia>().Property(pr => pr.Valor).HasPrecision(18, 2);

        // ============================================================
        // RELACIONES (cascade = borra en cadena, restrict = protege catálogos)
        // ============================================================

        // 1. Fuente → Receta (cascade)
        //    "una Fuente pertenece a UNA Receta; si borras la Receta, borra sus Fuentes"
        modelBuilder.Entity<Fuente>()
            .HasOne(f => f.Receta)
            .WithMany(r => r.Fuentes)
            .HasForeignKey(f => f.RecetaId)
            .OnDelete(DeleteBehavior.Cascade);

        // 2. RecetaIngrediente → Fuente (cascade)
        //    "un renglón de ingrediente pertenece a UNA Fuente; si borras la Fuente, borra sus renglones"
        modelBuilder.Entity<RecetaIngrediente>()
            .HasOne(ri => ri.Fuente)
            .WithMany(f => f.Ingredientes)
            .HasForeignKey(ri => ri.FuenteId)
            .OnDelete(DeleteBehavior.Cascade);

        // 3. Proceso → Receta (cascade)
        //    "un paso pertenece a UNA Receta; si borras la Receta, borra sus pasos"
        modelBuilder.Entity<Proceso>()
            .HasOne(p => p.Receta)
            .WithMany(r => r.Procesos)
            .HasForeignKey(p => p.RecetaId)
            .OnDelete(DeleteBehavior.Cascade);

        // 4. Costo → Receta (cascade)
        //    "un cálculo de costo pertenece a UNA Receta; si borras la Receta, borra sus cálculos"
        modelBuilder.Entity<Costo>()
            .HasOne(c => c.Receta)
            .WithMany(r => r.Costos)
            .HasForeignKey(c => c.RecetaId)
            .OnDelete(DeleteBehavior.Cascade);

        // 5. ConceptoCosto → Costo (cascade)
        //    "un renglón de concepto pertenece a UN cálculo de costo; si borras el Costo, borra sus conceptos"
        modelBuilder.Entity<ConceptoCosto>()
            .HasOne(cc => cc.Costo)
            .WithMany(c => c.Conceptos)
            .HasForeignKey(cc => cc.CostoId)
            .OnDelete(DeleteBehavior.Cascade);

        // 6. RecetaIngrediente → Ingrediente (restrict)
        //    "un renglón apunta a UN ingrediente del catálogo; NO se puede borrar un
        //    ingrediente si algún renglón lo usa (protege el catálogo)"
        modelBuilder.Entity<RecetaIngrediente>()
            .HasOne(ri => ri.Ingrediente)
            .WithMany()
            .HasForeignKey(ri => ri.IngredienteId)
            .OnDelete(DeleteBehavior.Restrict);

        // 7. RecetaIngrediente → Unidad (restrict)
        //    "un renglón apunta a UNA unidad del catálogo; NO se puede borrar una
        //    unidad si algún renglón la usa"
        modelBuilder.Entity<RecetaIngrediente>()
            .HasOne(ri => ri.Unidad)
            .WithMany()
            .HasForeignKey(ri => ri.UnidadId)
            .OnDelete(DeleteBehavior.Restrict);

        // 8. Receta → Categoria (restrict)
        //    "una receta apunta a UNA categoría del catálogo; NO se puede borrar una
        //    categoría si alguna receta la usa"
        modelBuilder.Entity<Receta>()
            .HasOne(r => r.Categoria)
            .WithMany()
            .HasForeignKey(r => r.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        // 9. Receta → Dificultad (restrict)
        //    "una receta apunta a UNA dificultad del catálogo; NO se puede borrar una
        //    dificultad si alguna receta la usa"
        modelBuilder.Entity<Receta>()
            .HasOne(r => r.Dificultad)
            .WithMany()
            .HasForeignKey(r => r.DificultadId)
            .OnDelete(DeleteBehavior.Restrict);

        // 10. Receta → Empaque (restrict, opcional)
        //    "una receta apunta a UN empaque del catálogo (o a ninguno: EmpaqueId null);
        //    NO se puede borrar un empaque si alguna receta lo usa"
        modelBuilder.Entity<Receta>()
            .HasOne(r => r.Empaque)
            .WithMany()
            .HasForeignKey(r => r.EmpaqueId)
            .OnDelete(DeleteBehavior.Restrict);

        // 11. Ingrediente → UnidadPresentacion (restrict)
        //    "un ingrediente apunta a UNA unidad del catálogo para su presentación;
        //    NO se puede borrar una unidad si algún ingrediente la usa"
        modelBuilder.Entity<Ingrediente>()
            .HasOne(i => i.UnidadPresentacion)
            .WithMany()
            .HasForeignKey(i => i.UnidadPresentacionId)
            .OnDelete(DeleteBehavior.Restrict);

        // 12. PrecioReferencia → Ingrediente (cascade)
        //    "una referencia de precio pertenece a UN ingrediente; si borras el
        //    ingrediente, se borran sus referencias de precio (son su historial)"
        modelBuilder.Entity<PrecioReferencia>()
            .HasOne(pr => pr.Ingrediente)
            .WithMany()
            .HasForeignKey(pr => pr.IngredienteId)
            .OnDelete(DeleteBehavior.Cascade);
    }



}
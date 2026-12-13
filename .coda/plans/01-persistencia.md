# 🗺️ Plan 01 — Persistencia (DbContext + EF Core SQLite)

> Estado: **Pendiente** · Prioridad: **Alta** (bloquea todo lo demás)
> Módulo: `Recetario.Infrastructure`

## Objetivo

Conectar los proyectos (`App → Infrastructure → Core`), instalar EF Core
SQLite y dejar la BD creándose sola al primer arranque con sus catálogos
sembrados.

## Pasos

1. **Referencias entre proyectos**
   - `Recetario.Infrastructure` → referencia `Recetario.Core`
   - `Recetario.App` → referencia `Recetario.Infrastructure`
2. **Paquetes NuGet** (en Infrastructure)
   - `Microsoft.EntityFrameworkCore.Sqlite`
   - `Microsoft.EntityFrameworkCore.Design` (para `dotnet ef`)
3. **DbContext**
   - `RecetarioDbContext : DbContext` con `DbSet<>` para las 11 entidades.
   - Configuración con `modelBuilder` (en `OnModelCreating`): PKs, FKs,
     relaciones, `decimal(18,4)` para pesos/precios, índices en FKs.
   - Restricción: `CostoEmpaque` solo tiene sentido si `RequiereEmpaque`
     (validación en app, no en BD).
4. **Cadena de conexión**
   - Ruta: `Path.Combine(FileSystem.AppDataDirectory, "recetario.db")`.
   - Inyectada desde App (Infrastructure no conoce MAUI: recibe la ruta por
     constructor o por `DbContextOptions`).
5. **Seed de catálogos**
   - Unidades: g, kg, ml, L, taza, cucharada, oz, lb, und.
   - Conversiones base: kg→g (1000), L→ml (1000), oz→g (28.3495), lb→g (453.592),
     taza→ml (240), cucharada→ml (15).
   - Categorías y dificultades iniciales (Jeison define la lista).
   - Ejecutar solo si la tabla está vacía (idempotente).
6. **Migración inicial**
   - `dotnet ef migrations add Inicial`
   - `Database.Migrate()` en `MauiProgram` al arrancar.
7. **Prueba de humo**: app arranca y crea `recetario.db` con las tablas.

## Criterios de aceptación

- [ ] `dotnet build` de la solución sin errores.
- [ ] BD creada con las 11 tablas y sus FKs.
- [ ] Catálogos sembrados al primer arranque.
- [ ] Revisión del agente `revisor-codigo` sin hallazgos rojos.
- [ ] Revisión del agente `seguridad`: cadena de conexión sin secretos, sin SQL manual.

## Agentes involucrados

`revisor-codigo` (revisión post-implementación) · `seguridad` (cadena de conexión, permisos)

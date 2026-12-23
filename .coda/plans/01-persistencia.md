# 🗺️ Plan 01 — Persistencia (DbContext + EF Core SQLite)

> Estado: **✅ COMPLETADO (2026-12-15)** · Prioridad: **Alta** (bloquea todo lo demás)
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

- [x] `dotnet build` de la solución sin errores.
- [x] BD creada con las 11 tablas y sus FKs.
- [x] Catálogos sembrados al primer arranque.
- [x] Revisión del agente `revisor-codigo` sin hallazgos rojos (se corrigió el
      bloque duplicado en `OnModelCreating` que detectó).
- [x] Revisión del agente `seguridad`: cadena de conexión sin secretos, sin SQL
      manual. Observaciones aplicadas: sin permisos de red en el manifest,
      `allowBackup="false"`.

## Notas de implementación (histórico)

- Precisión decimal acordada: **(18,2)** — máximo 2 decimales (Jeison, 2026-12-15).
- Unidades sembradas con nombres de Jeison: gr, kg, lb, oz, ml, lt, taza,
  cucharada, cucharadita, und.
- Conversiones sembradas: kg→gr 1000, lb→gr 453.592, oz→gr 28.3495, lt→ml 1000,
  taza→ml 240, cucharada→ml 15, cucharadita→ml 5.
- La migración `Inicial` se regeneró antes del commit para incluir la precisión
  (nunca se había versionado, así que no hubo que escribir migración de cambio).
- Prueba de humo hecha en emulador (AVD pixel_6, android-36): `recetario.db`
  creada en el sandbox con las 11 tablas y catálogos verificados con sqlite3.

## Agentes involucrados

`revisor-codigo` (revisión post-implementación) · `seguridad` (cadena de conexión, permisos)

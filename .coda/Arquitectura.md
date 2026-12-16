# 🏗️ Arquitectura y tecnologías — Recetario de Pastelería

> Stack decidido y vigente. Si se agrega o cambia una tecnología, se actualiza
> esta tabla primero y luego el código.

## Stack general

| Área | Tecnología | Versión | Notas |
|---|---|---|---|
| Lenguaje | C# | 14 / .NET 10 | Stack natural de Jeison |
| UI | .NET MAUI (XAML) | 10 | Un solo APK Android; MVVM |
| BD | SQLite embebido | — | Nace en el celular al primer arranque |
| ORM | Entity Framework Core | 10 | Code-first + migraciones |
| IDE | VS Code + extensión C# | — | En Arch Linux |

## Estructura de la solución

```
Recetario.App/            ← Frontend MAUI: XAML, navegación (AppShell), DI en MauiProgram
Recetario.Core/           ← Entidades + lógica de cálculo (costos, conversiones, reformulación)
Recetario.Infrastructure/ ← EF Core: DbContext, configuración de entidades, repositorios
Recetario.Core.Tests/     ← Pruebas xUnit de Core (entidades, casos de uso, cálculo)
```

**Regla de dependencias:** `App → Infrastructure → Core` (nunca al revés).
Core no referencia nada de MAUI ni de EF: es C# puro, portable y testeable.

## Paquetes NuGet

| Proyecto | Paquete | Para qué |
|---|---|---|
| Infrastructure | `Microsoft.EntityFrameworkCore.Sqlite` | Proveedor SQLite + migraciones |
| Infrastructure | `Microsoft.EntityFrameworkCore.Design` | Comandos `dotnet ef` (migraciones) |
| App | `Microsoft.Extensions.DependencyInjection` (incluido en MAUI) | DI en MauiProgram |

**Herramienta local** (`dotnet-tools.json` en la raíz, versionada):

| Tool | Versión | Para qué |
|---|---|---|
| `dotnet-ef` | 11.0.1 | Generar/aplicar migraciones. Se invoca `dotnet dotnet-ef ...` |

> Se agregan a medida que se necesiten. Antes de usar un paquete nuevo,
> verificar que ya no exista uno equivalente en el proyecto.

## Módulos de Core (planeados)

| Módulo | Responsabilidad | Estado |
|---|---|---|
| `Entities/` | Entidades del modelo (ver ModeloDatos.md) | ✅ Creadas (11 entidades) |
| `Calculo/` (costos) | Motor de costos: materia prima + merma 10% + mano de obra + ganancia → precio de venta | ⬜ Pendiente |
| `Calculo/` (conversiones) | Motor de conversiones de unidades (dirigidas + composición por unidad base g/ml) | ⬜ Pendiente |
| `Calculo/` (fórmulas) | Baker's percentage, reformulación y combinación de recetas | ⬜ Pendiente |

## Proyecto de pruebas

- **`Recetario.Core.Tests`** (xUnit, .NET 10) — referencia `Recetario.Core`.
- Estructura: `Entities/` (defaults y navegaciones), `CasosDeUso/` (flujos de
  negocio en memoria), `Calculo/` (cuando exista el motor).
- Estado: **12/12 pruebas en verde** (2026-12-13).
- Convenciones y rutina de seguimiento: ver [`plans/04-testing.md`](plans/04-testing.md).

## Ramas

| Rama | Uso |
|---|---|
| `main` | Producción — estable, lista para usar |
| `dev` | Desarrollo — trabajo diario |
| `test` | Pruebas — experimentos antes de integrar a `dev` |

Flujo: `test → dev → main`.

## Frontend (MAUI)

- **Patrón:** MVVM con `CommunityToolkit.Mvvm` (source generators, `ObservableProperty`).
- **Navegación:** Shell con rutas (`AppShell.xaml`).
- **DI:** registro de servicios en `MauiProgram.cs` (DbContext, repositorios, servicios de Core).
- **Páginas planeadas:** lista de recetas → detalle/receta → comparación de fuentes → costos.

## Base de datos

- Archivo en `FileSystem.AppDataDirectory/recetario.db` (sandbox privado de la app).
- Migraciones automáticas al primer arranque (`Database.Migrate()` en MauiProgram).
- **Seed de catálogos** al primer arranque (`DbSeeder.Seed()` en MauiProgram, idempotente):
  unidades (gr, kg, lb, oz, ml, lt, taza, cucharada, cucharadita, und),
  conversiones base, categorías (7) y dificultades (3).
- **Precisión decimal:** (18,2) en columnas monetarias y cantidades.
- **Manifest Android:** sin permisos de red (app 100% offline por ahora),
  `allowBackup="false"` (la BD no sale del sandbox en backups; respaldos con
  scripts propios de Jeison).
- **Design-time factory** (`RecetarioDbContextFactory`): permite `dotnet ef`
  fuera de MAUI, apuntando a una BD desechable.
- **Imágenes:** archivos en `FileSystem.AppDataDirectory/imagenes/` (no base64 — decisión del modelo).

## Flujo de trabajo con Coda

1. Plan en `.coda/plans/` antes de codificar un módulo.
2. Jeison escribe el código; Coda guía y revisa (o escribe junto cuando Jeison lo pida).
3. Verificación: `dotnet build` de la solución + `dotnet ef` para validar migraciones.
4. Commits con mensaje descriptivo; el pipeline de git lo maneja Jeison.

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
| `Entities/` | Entidades del modelo (ver ModeloDatos.md) | ✅ Creadas (11 entidades + Empaque) |
| `Calculo/` (costos) | `CalculadoraCostos`: materia prima (regla de 3) + merma % + mano de obra + ganancia % + empaque después de ganancia → precio de venta | ✅ Implementada (2026-12-18), caso de referencia en verde |
| `Calculo/` (conversiones) | Motor de conversiones de unidades (dirigidas + composición por unidad base g/ml) | ✅ Implementado (`ConversionService`) |
| `Calculo/` (fórmulas) | Baker's percentage, reformulación y combinación de recetas | ✅ Implementado (`ServicioFormulas`, 2026-12-19); reformulación ✅ (2026-12-23) |

## Frontend MAUI (estado)

| Pieza | Estado |
|---|---|
| CRUD de recetas (Lista/Detalle/Editar + ViewModels + servicios) | ✅ Completo (2026-12-18, commit `87f5efd`) |
| Wizard de receta (4 secciones colapsables, guardado progresivo) | ✅ Completo (2026-12-19) |
| FuentesPage (listar fuentes + crear receta desde fuente) | ✅ Completo (2026-12-19) |
| Tema oscuro + estilos (Tarjeta, BotonExito, BotonDestacado...) | ✅ Completo (2026-12-19) |
| Fórmulas en detalle (toggle panadero/pastelero) | ✅ Completo (2026-12-19) |
| Costos en detalle (PAX, merma, mano de obra, ganancia) | ✅ Completo (2026-12-19) |
| Comparación de fuentes (toggle VS + tabla comparativa) | ✅ Completo (2026-12-20) |
| Fuente activa en wizard (sección 3 muestra solo la fuente elegida) | ✅ Completo (2026-12-21) |
| Empaques en UI (catálogo CRUD: lista + crear/editar/eliminar) | ✅ Completo (2026-12-22) |
| Filtros en Mis recetas (fuente, categoría, dificultad + leyendas) | ✅ Completo (2026-12-22) |
| Tarjetas rediseñadas (Mis recetas e Ingredientes: franja de color, badge, chevron) | ✅ Completo (2026-12-22) |
| Precios de referencia sembrados (sin internet) + tabla PreciosReferencia | ✅ Completo (2026-12-22) |
| Pantalla de Ajustes (proveedor/API key/modelo opcionales, en el teléfono) | ✅ Completo (2026-12-22) |
| Icono de app (logo libro + tenedor dorado, recreado en SVG) | ✅ Completo (2026-12-22, v2) |
| Logo en menú hamburguesa (FlyoutHeader) + iconos nuevos del menú | ✅ Completo (2026-12-23) |
| Reformulación en detalle (peso objetivo → gramajes escalados) | ✅ Completo (2026-12-23) |
| Búsqueda de precios por internet (usa la API key del usuario de Ajustes) | ✅ Completo (2026-12-23): botón 🌐 en Ingredientes → pantalla de aprobación (referencias + promedio por ingrediente) → aplicar solo lo marcado. Servicio `ServicioPreciosInternet` en Core (OpenAI/GEAI/Anthropic/Gemini). Probado sin llave y con llave inválida; camino feliz con la llave del usuario |
| Empaques en cálculo de costos (usar el empaque de la receta) | ✅ Completo — ya estaba implementado; verificado E2E (2026-12-23) |
| Manejo global de excepciones + endurecer parseo de formularios | ⬜ Pendiente (seguridad, para el final) |
| Warnings de build (DisplayAlert obsoleto, NuGet vulnerables) | ⬜ Pendiente (para el final, decisión de Jeison) |

## Proyecto de pruebas

- **`Recetario.Core.Tests`** (xUnit, .NET 10) — referencia `Recetario.Core`.
- Estructura: `Entities/` (defaults y navegaciones), `CasosDeUso/` (flujos de
  negocio en memoria), `Calculo/` (conversiones y costos).
- Estado: **39/39 pruebas en verde** (2026-12-21), incluye el caso de
  referencia de costos de Jeison (77 + 7.7 + 42.35 = 127.05 × 1.8 = 228.69/unidad,
  ×15 pax = 3.430,35) como prueba sagrada.
- Suite de costos (10 casos, 2026-12-19): validaciones fail-fast con
  `Assert.Throws` (pax inválido como `[Theory]`, peso 0, fuente sin
  ingredientes, conceptos incompletos), empaque con cajas completas
  (`Ceiling`), ganancia sin empaque, y renglones suman ~100%. Helper
  `CrearEscenarioBase()` evita duplicar el Arrange en cada test.
- Hallazgo: la calculadora solo redondea `PrecioPorUnidad` y `TotalPax`;
  los renglones intermedios viajan sin redondear (comparar con `Math.Round`
  en los tests).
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
- **Seed de ingredientes con precios (2026-12-22):** 10 ingredientes básicos con
  presentación comercial + 3-4 precios reales de tiendas colombianas
  (D1, Ara, Jumbo, Éxito, Carulla) en `PreciosReferencia` + promedio como
  `ValorPresentacion`. Completa ingredientes viejos en ceros; respeta los
  editados por el usuario. Sin internet ni API keys.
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

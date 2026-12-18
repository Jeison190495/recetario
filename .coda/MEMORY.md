# MEMORY

This file stores durable learned context for the coding agent and the user.
Do not duplicate instructions already captured in `AGENTS.md`.

## Stable User Preferences

## Stable Project Preferences

## Important Decisions
- Entidad Empaque creada (2026-12-18): Receta usa EmpaqueId/Empaque (null = sin empaque) en vez de RequiereEmpaque/CostoEmpaque; Empaque tiene Nombre, UnidadesPorEmpaque, Costo, PorcentajeManejo. Migración AgregaEmpaque aplicada. Empaque NO se siembra en DbSeeder (decisión de Jeison, por ahora).
## Learned Facts
- Fórmula de costos confirmada con la hoja de Jeison (captura Screenshot_20261204_204337.png): materia prima por unidad (regla de 3 por ingrediente) → merma 10% sobre MP → + mano de obra fija/unidad → ganancia % sobre (MP+merma+MO) → + empaque DESPUÉS de ganancia (solo recuperación, Ceiling de cajas) → total unidad × pax. Caso referencia: 77 + 7.7 + 42.35 = 127.05 × 1.8 = 228.69/unidad; ×15 pax = 3.430,35.
- No hay .sln en la raíz del repo: compilar/probar por proyecto (dotnet build/test Recetario.Core/...csproj). Migraciones EF: `dotnet ef migrations add <Nombre> --project Recetario.Infrastructure --startup-project Recetario.Infrastructure` (hay design-time factory).
## Known Gotchas
- Gotcha ConversionService: compara unidades por Id (no inventar `new Unidad { Id = 1 }`, pasar las instancias reales del catálogo) y su Validar exige navegaciones UnidadOrigen/UnidadDestino cargadas, no solo los Ids — también en los tests.
## Source-of-Truth Pointers

## Things To Re-Validate

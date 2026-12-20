# MEMORY

This file stores durable learned context for the coding agent and the user.
Do not duplicate instructions already captured in `AGENTS.md`.

## Stable User Preferences

## Stable Project Preferences
- TODOs para Jeison en ViewModels: NO dejar el código de la solución en el comentario. Decir QUÉ hay que hacer de forma explícita pero sin dar el código exacto (ej: "carga la lista de dificultades desde servicioCatalogos"), para que él piense la implementación. Excepciones: sí mostrar cómo se navega (rutas Shell, "..") y cómo se llama un método con parámetros (metodo(param1, param2)) cuando no los conozca.
## Important Decisions
- Entidad Empaque creada (2026-12-18): Receta usa EmpaqueId/Empaque (null = sin empaque) en vez de RequiereEmpaque/CostoEmpaque; Empaque tiene Nombre, UnidadesPorEmpaque, Costo, PorcentajeManejo. Migración AgregaEmpaque aplicada. Empaque NO se siembra en DbSeeder (decisión de Jeison, por ahora).
- Fórmulas (2026-12-19): los % se calculan al vuelo, NUNCA se guardan en BD (no migración; RecetaIngrediente.Porcentaje queda intacta sin usar). Vista panadera = primer ingrediente de la lista es base 100%; vista pastelera = % del total. Sin clasificación TipoBase en catálogos (rechazada por sobreingeniería, decisión de Jeison).
## Learned Facts
- Fórmula de costos confirmada con la hoja de Jeison (captura Screenshot_20261204_204337.png): materia prima por unidad (regla de 3 por ingrediente) → merma 10% sobre MP → + mano de obra fija/unidad → ganancia % sobre (MP+merma+MO) → + empaque DESPUÉS de ganancia (solo recuperación, Ceiling de cajas) → total unidad × pax. Caso referencia: 77 + 7.7 + 42.35 = 127.05 × 1.8 = 228.69/unidad; ×15 pax = 3.430,35.
- No hay .sln en la raíz del repo: compilar/probar por proyecto (dotnet build/test Recetario.Core/...csproj). Migraciones EF: `dotnet ef migrations add <Nombre> --project Recetario.Infrastructure --startup-project Recetario.Infrastructure` (hay design-time factory).
- CRUD de recetas (Plan 03) COMPLETO (2026-12-18): Jeison implementó los 9 comandos [RelayCommand] de los 3 ViewModels (Lista/Detalle/Editar); build 0 errores y 22/22 tests pasan. Lecciones que ya domina: async Task + await (no Task.CompletedTask suelto), asignar a propiedades PascalCase no a campos generados, servicios síncronos se llaman sin await, y null-check antes de usar la receta en CargarDatosAsync.
- CRUD post-revisión (2026-12-19): Jeison corrigió los 2 críticos él mismo (Detalle/Editar ViewModels → AddTransient, lecturas con AsNoTracking). Aprendió que AsNoTracking va antes de ejecutar la consulta (FirstOrDefault/ToList la ejecutan). Warnings de build (DisplayAlert obsoleto, NuGet vulnerables) se dejan para el final del proyecto por decisión de Jeison. Pendientes de seguridad: manejo global de excepciones + parseo/límites del formulario.
- Tests de costos completados (2026-12-19): 32/32 en verde. Jeison escribió el test pax=0 (aprendió Assert.Throws/fail-fast tras 2 intentos: primero esperaba ceros, luego lanzaba él la excepción). Coda hizo el refactor CrearEscenarioBase() y los 9 restantes. Hallazgo: CalculadoraCostos solo redondea PrecioPorUnidad y TotalPax; renglones intermedios viajan sin redondear (comparar con Math.Round en tests).
- Robustez del CRUD completada (2026-12-19): Parte A = validaciones de formulario en EditarRecetaViewModel (errores acumulados, peso con doble TryParse cultura actual + invariante, límites nombre 100/desc 500, obligatoriedades); Parte B = ViewModelBase con EjecutarSeguroAsync(Func<Task>) envolviendo comandos async en los 3 ViewModels (patrón envoltorio: comando de 2 líneas + método interno). Build 0 errores, 33/33 tests. Jeison aprendió: errores en cascada (atacar el primero), using apunta a
- namespace no a clase (System.Diagnostics vs Debug), out reutilizado sin redeclarar.
- ServicioFormulas COMPLETO (2026-12-19): 3 vistas + helper ConvertirAGramos; 39/39 tests. Toggle UI HECHO: Picker Panadero/Pastelero en DetalleRecetaPage + FormulaFuenteVista + CalcularFormulas en DetalleRecetaViewModel. ServicioFormulas es Singleton en MauiProgram (conversiones del catálogo con Includes + unidad "gr"). Módulo de fórmulas COMPLETO.
## Known Gotchas
- Gotcha ConversionService: compara unidades por Id (no inventar `new Unidad { Id = 1 }`, pasar las instancias reales del catálogo) y su Validar exige navegaciones UnidadOrigen/UnidadDestino cargadas, no solo los Ids — también en los tests.
- CommunityToolkit.Mvvm se traga silenciosamente las excepciones no manejadas en comandos async [RelayCommand] (el botón "no hace nada" sin error) → por eso existe ViewModelBase.EjecutarSeguroAsync. API de alertas actual: Shell.Current.DisplayAlertAsync (DisplayAlert obsoleto, genera warnings).
## Source-of-Truth Pointers

## Things To Re-Validate

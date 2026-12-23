# 🗺️ Plan 04 — Testing y seguimiento de calidad

> Estado: **Activo** (transversal a todos los módulos)
> Módulo: `Recetario.Core.Tests` (xUnit)

## Objetivo

Tener siempre la suite en verde antes de avanzar de módulo, y usar las pruebas
como material de aprendizaje y red de seguridad.

## Estructura del proyecto de pruebas

```
Recetario.Core.Tests/
├── Entities/          ← pruebas de entidades (defaults, navegaciones)
├── Calculo/
│   ├── ConversionServiceTests.cs
│   ├── CalculadoraCostosTests.cs
│   └── ServicioFormulasTests.cs
└── CasosDeUso/        ← escenarios completos de negocio
```

## Convenciones de pruebas

- Naming: `Metodo_Condicion_ResultadoEsperado`
  (ej. `Convertir_KgAG_DevuelveMultiplicadoPor1000`).
- Un `Assert` por concepto; datos concretos (no random).
- El caso de referencia de costos de Jeison es **prueba sagrada**: si falla,
  se detiene el avance hasta resolverlo.
- Casos de uso en `CasosDeUso/`: simulan un flujo completo (crear receta →
  calcular costo → escalar fórmula) con objetos en memoria.

## Rutina de seguimiento (cada sesión de trabajo)

1. Al empezar: `dotnet test` — confirmar que la suite está verde.
2. Al terminar un cambio: `dotnet test` de nuevo + `dotnet build` de la solución.
3. Reporte del agente `tester`: N pruebas, M pasaron, K fallaron.
4. Si hay rojos: no se avanza de módulo hasta resolverlos.

## Cobertura objetivo

| Módulo | Cobertura mínima |
|---|---|
| Conversiones | 90% |
| Costos | 90% (incluye caso de referencia exacto — ✅ en verde 2026-12-18) |
| Fórmulas | 85% |
| Entidades | estructural (defaults y navegaciones) |

> Estado 2026-12-18: 22/22 pruebas en verde. Pendiente en costos: 10 casos
> adicionales (validaciones fail-fast, cajas completas con Ceiling, ganancia
> sin empaque, renglones suman ~100%) — asignados a Jeison como práctica.
> **✅ Completado 2026-12-19: 32/32 en verde.** Jeison escribió el test de
> pax=0 (aprendió `Assert.Throws` y fail-fast); Coda aportó el refactor del
> escenario base (`CrearEscenarioBase()`) y los 9 restantes. Hallazgo: la
> calculadora solo redondea PrecioPorUnidad y TotalPax — los renglones
> intermedios (EmpaquePorUnidad etc.) viajan sin redondear.

## Agentes involucrados

`tester` (dueño de este plan) · `revisor-codigo` (calidad de las pruebas mismas)

# 🗺️ Plan 02 — Motor de cálculo (Core)

> Estado: **✅ Completo** (costos ✅, conversiones ✅, fórmulas ✅ — reformulación verificada E2E 2026-12-23) · Prioridad: **Alta**
> Módulo: `Recetario.Core/Calculo/`

## Objetivo

Implementar en Core la lógica pura de cálculo: costos, conversiones de
unidades y porcentajes de fórmula. Sin BD ni UI: métodos puros, 100% testeables.

## Módulos

### 2.1 — Conversiones de unidades (`ConversionService`)

> **Avance (2026-12-15):** implementado por Jeison en `Recetario.Core/Calculo/ConversionService.cs`.
> Compila sin errores. Falta: pruebas unitarias y commit.

- Convertir una cantidad entre unidades usando la tabla `ConversionUnidad`.
- Buscar conversión directa; si no existe, componer pasando por unidad base
  (g para masa, ml para volumen).
- Detectar unidades incompatibles (g → ml sin densidad = error, no inventar).
- **Casos de prueba**: kg→g, oz→lb (comuesta), taza→ml, g→taza (inversa),
  g→ml (debe fallar).

**Diseño final (escrito por Jeison):**
- Primary constructor con `IEnumerable<ConversionUnidad>` (C# 12).
- `Convertir(cantidad, origen, destino)`: early returns — misma unidad →
  un paso vía `FactorEntre` → composición de dos pasos (puente) →
  `InvalidOperationException` si no hay camino.
- Helper privado `FactorEntre(desde, hasta)`: busca directa (factor) e
  inversa (1/factor); devuelve `decimal?` (null = no hay camino de un paso).
- Composición: `foreach` sobre las conversiones que tocan a origen por
  cualquiera de sus dos lados (Caso A sale de origen: multiplica;
  Caso B llega a origen: divide), y conecta la unidad intermedia con destino.
- Estilo de Jeison: tipos explícitos (sin `var`), `!= null` (sin `is not null`).
- Validación fail-fast en constructor (`Validar`): navegaciones cargadas y
  factor > 0. Warnings NRT resueltos con `!` (garantía de Validar) y
  `ConversionUnidad?` en `FirstOrDefault`. 0 warnings, 0 errores.

### 2.2 — Costos (`CalculadoraCostos`)

> **Avance (2026-12-18):** implementada completa por Coda a petición de Jeison
> ("hazlo porque me dejé perdido"). Suite 22/22 en verde, incluido el caso de
> referencia exacto. Pendiente: los 10 casos de prueba adicionales (validaciones,
> cajas completas, ganancia sin empaque...) — práctica para Jeison.

Entrada: receta + fuente + PAX + `ConceptoCosto[]` (merma, mano de obra, ganancia).
Salida: `ResultadoCosto` (MP/merma/MO/subtotal/ganancia/empaque por unidad,
precio por unidad, total pax, renglones con % de participación).

Reglas de negocio (de Jeison):
- Materia prima = **recuperación**, no ganancia. Regla de 3: presentación
  estructurada (`CantidadPresentacion` + `UnidadPresentacion`) → costo por gramo.
- Merma por defecto 10% (configurable), sobre la MP por unidad.
- Ganancia como % sobre el subtotal (MP + merma + MO), SIN empaque.
- Empaque solo si `receta.Empaque != null`: cajas completas (`Math.Ceiling`),
  + % de manejo, repartido entre pax, DESPUÉS de la ganancia (solo recuperación).
- Redondeo solo al final (`Math.Round` a 2 decimales).
- La unidad gramo se inyecta por constructor (del catálogo, no inventada —
  el ConversionService compara por Id).

**Caso de referencia (pasa exacto en pruebas)**: 15 pax, unidad 56.6 g, materia
prima 77/unidad, merma 10%, ganancia 80% → costo total 228.69/unidad,
3.430,35 para las 15 pax.

### 2.3 — Fórmulas (`ServicioFormulas`)

- Baker's percentage: cada ingrediente como % del total (o % sobre la harina,
  según preferencia — decidir con Jeison).
- Convertir gramaje ↔ %.
- Escalar fórmula a un peso de unidad objetivo (ej. receta de 850 g → unidad
  de 56.6 g). **UI lista (2026-12-23):** bloque "Reformular" en la sección
  Fórmula del detalle (peso objetivo + tabla de gramajes escalados).
- Combinar 2+ recetas (base de la reformulación). ⬜ Pendiente (futuro).

## Criterios de aceptación

- [ ] Todos los métodos puros, sin dependencias de EF/MAUI.
- [ ] `decimal` en todo el flujo de dinero/pesos.
- [ ] Caso de referencia de costos pasa exacto en pruebas.
- [ ] Conversiones compuestas e inversas funcionan; incompatibles fallan con excepción clara.
- [ ] Cobertura de pruebas > 80% en los servicios de cálculo.

## Agentes involucrados

`tester` (diseña casos y ejecuta suite) · `revisor-codigo` (revisión) · `seguridad` (overflow/negativos)

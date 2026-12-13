# 💡 Recetario de Pastelería — App multiplataforma

> Estado: **Idea** (sin stack definido, sin fecha de arranque)
> Rol de Jeison: dueño del producto y del conocimiento de dominio (pastelería).
> Rol de Coda: ayudar a ajustar la idea, proponer arquitectura y guiar.

## 🎯 Objetivo

Pasar todo su recetario físico de pastelería a una app que funcione igual de
bien en **celular, tablet y PC**, con base de datos propia y herramientas de
comparación y reformulación de fórmulas que hoy hace a mano con hojas sueltas.

## ✨ Funcionalidades (lluvia de ideas inicial)

### Núcleo del recetario
- [ ] Recetas con ingredientes **cargados desde la base de datos**
- [ ] Ingredientes mostrados en **desplegables** (selects) al crear/editar
- [ ] Campos por ingrediente: **cantidad, tipo de peso/unidad**
- [ ] **Conversiones de unidades fáciles** (g ↔ kg ↔ oz ↔ lb, ml ↔ L, tazas, etc.)
- [ ] **Imagen del producto terminado** por receta
- [ ] Agregar nuevas recetas cuando quiera

### Comparación de fuentes (lo que hacía con hojas sueltas)
- [ ] Una misma receta puede tener **varias fuentes** (ej. 3 versiones de la
  misma receta tomadas de distintos lados)
- [ ] Vista de **tabla comparativa**: cada columna = una fuente, filas =
  ingredientes, para "nivelar" qué versión usar
- [ ] Poder **agregar más fuentes** a la comparación

### Reformulación de fórmulas (la joya de la corona)
- [ ] Elegir 2+ recetas (ej. receta 1 y 3) y **generar una nueva receta** (ej. 5)
  a partir de ellas ("Reformular")
- [ ] La nueva receta es **editable e independiente**
- [ ] Al editar, **validación con indicadores**: flechitas ↑↓ que indiquen si
  hay que subir/bajar un ingrediente para nivelar la fórmula
- [ ] **Configuración de rangos de modificación** por ingrediente (ej. "la
  harina puede variar ±5%") que guían la validación
- [ ] Cálculo de **porcentajes de la fórmula** (baker's percentage) y
  reformulación proporcional
- [ ] **Convertir formulación a %**: tomar cualquier receta (con sus gramos)
  y mostrarla como porcentajes — cada ingrediente como % del total de la
  fórmula (o % sobre la harina, estilo baker's percentage, según se prefiera).
  Útil para comparar recetas de distinto tamaño y como paso previo a la
  reformulación

### Costos y rentabilidad (módulo de negocio)
Basado en la hoja de cálculo real de Jeison (ver captura de referencia del
2026-12-04). El flujo es una **hoja de cálculo viva** con 3 zonas:

#### Zona 1 — Encabezado de producción
- [ ] **PAX**: cuántas unidades/porciones se van a producir (ej. 15)
- [ ] **Peso und**: cuánto debe pesar cada unidad (ej. 56.6 g)
- [ ] La app valida: PAX × peso und ≈ peso total de la receta elegida

#### Zona 2 — Tabla de formulación y conversión
- [ ] Tabla comparativa: cada receta es un grupo de columnas
  (peso · und medida · %)
- [ ] **Columna "receta a calcular"**: se elige una receta base y la app
  convierte sus % al gramaje final según el peso de unidad del encabezado
  (ej. receta de 850 g con % 58.8% harina → unidad de 56.6 g → 33.3 g harina)
- [ ] **Selección de la receta base**: por defecto es la primera receta, pero
  el usuario puede cambiarla (seleccionar receta 2) y la columna se
  **recalcula sola** con los pesos base de esa receta
- [ ] **Cálculo combinado**: si se seleccionan X recetas (2 o más), la columna
  "a calcular" hace la **suma/combinación** de ellas y el cálculo
  correspondiente (es el mismo motor de la reformulación: elegir receta 1 y 3
  → nueva fórmula → escalar al peso de unidad)
- [ ] **Columna precio** por ingrediente (costo de materia prima de la receta)
- [ ] Fila TOTAL con peso, % y costo

#### Zona 3 — Sección de costos (por unidad y total para X pax)
- [ ] **Materia prima** (recuperación, no ganancia)
- [ ] **Margen de error 10%** (merma/desperdicio — configurable)
- [ ] **Mano de obra / servicios**
- [ ] **Ganancia** (porcentaje configurable)
- [ ] **Costo total** → precio de venta sugerido
- [ ] Cada fila muestra: valor por unidad, total para las X pax, y % de
  participación en el costo final
- [ ] Ejemplo real de Jeison (15 pax, unidad 56.6 g): materia prima 77/unidad
  → con margen 10% + mano de obra + ganancia 80% → costo total 228.69/unidad
  (3.430,35 para las 15 pax)
- [ ] **Modo manual alternativo**: escribir el costo total a mano para recetas
  viejas o sin precios cargados

## 🗃️ Base de datos

Abierta: SQLite (simple, local) o algo robusto (PostgreSQL) si la app va con
backend. Decidir junto al stack.

## ❓ Decisiones pendientes (a definir antes de arrancar)

1. **Stack multiplataforma**: ✅ DECIDIDO — **.NET MAUI** (stack natural de
   Jeison, C# end-to-end).
2. **Arquitectura**: ✅ DECIDIDO — capas separadas (Core/Domain, Infrastructure,
   Frontend) que compilan juntas a **un solo APK**. SQLite embebido.
3. **Modelo de datos**: receta → fuentes → ingredientes → unidades → conversiones
   → precios (para el módulo de costos).
4. **Alcance del MVP**: ¿qué se construye primero? (sugerencia: núcleo del
   recetario primero, comparación después, reformulación al final; costos puede
   ir temprano porque es lógica simple y de alto valor).

## 💡 Notas

- Jeison tiene experiencia y conocimiento del dominio: él valida las reglas de
  negocio (nivelación, rangos, conversiones reales de pastelería).
- Este proyecto es ideal para combinar con **docker-images** (si va con backend)
  y para practicar front-end, que Jeison quiere aprender bien.

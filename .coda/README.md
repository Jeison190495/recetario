# 📁 `.coda/` — Espacio de trabajo del proyecto

> Documentación viva del proyecto y espacio de trabajo de Coda.
> Nada de aquí compila ni se despliega: es el "cerebro" del proyecto.
> El README.md de la raíz es la vitrina; esta carpeta es la cocina.

## Contenido

| Ruta | Qué es | Cuándo se actualiza |
|---|---|---|
| [`ModeloDatos.md`](ModeloDatos.md) | 📐 Fuente de verdad del modelo de datos (entidades, relaciones, decisiones) | Al cambiar el modelo (nueva entidad, campo, relación) |
| [`Arquitectura.md`](Arquitectura.md) | 🏗️ Infraestructura tecnológica: stack, capas, paquetes NuGet, estructura de proyectos, ramas | Al agregar/ cambiar tecnologías o dependencias |
| [`Convenciones.md`](Convenciones.md) | 📏 Reglas de código: naming, estilo C#, patrones acordados | Al acordar una nueva convención con Jeison |
| `agents/` | 🤖 Subagentes de Coda: [`seguridad`](agents/seguridad.md), [`revisor-codigo`](agents/revisor-codigo.md), [`tester`](agents/tester.md) | Al crear un agente nuevo |
| `artifacts/` | 📦 Artefactos generados: capturas de referencia, documentos exportados, reportes | Cuando se genere un documento/captura de referencia |
| `plans/` | 🗺️ Planes: [01 persistencia](plans/01-persistencia.md), [02 motor de cálculo](plans/02-motor-calculo.md), [03 CRUD recetas](plans/03-crud-recetas.md), [04 testing](plans/04-testing.md) | Al planear un módulo nuevo |
| `tmp/` | 🗑️ Archivos temporales de trabajo (se pueden borrar sin miedo) | — |

## Reglas de uso

1. **ModeloDatos.md manda**: si el código y el modelo discrepan, se corrige el
   código (o se actualiza el modelo primero, con acuerdo de Jeison).
2. Los planes en `plans/` se escriben **antes** de codificar un módulo y se
   marcan como completados al terminar (no se borran: quedan de histórico).
3. `tmp/` se limpia al cerrar sesión; lo demás es documentación permanente.
4. Jeison escribe el código él mismo para aprender: Coda guía, explica y
   revisa. Los planes y docs son el material de estudio.

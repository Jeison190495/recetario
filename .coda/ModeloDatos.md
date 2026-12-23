# 🗃️ Modelo de datos — Recetario de Pastelería

> Fuente de verdad del modelo. Corregido a partir de `modelado.xlsx` (2026-12-13).
> Regla general: en la BD solo se guarda lo que el usuario digita; los totales
> y porcentajes agregados se calculan **en vivo** en `Recetario.Core`.
>
> **Precisión decimal (2026-12-15):** todas las columnas `decimal` se guardan
> con precisión **(18,2)** — máximo 2 decimales. Acordado con Jeison.

## Entidades

### Receta
| Campo | Tipo | Notas |
|---|---|---|
| Id | int (PK) | auto-increment |
| Nombre | string | |
| Descripcion | string? | opcional |
| PesoProducto | decimal | peso final por unidad (g) |
| CategoriaId | int (FK → Categoria) | |
| DificultadId | int (FK → Dificultad) | |
| EmpaqueId | int? (FK → Empaque) | null = la receta no requiere empaque — **cambio 2026-12-18**, migración `AgregaEmpaque` |
| FechaCreacion | DateTime | auditoría |

Navegación: `List<Fuente>`, `List<Proceso>`, `List<Costo>`, `Empaque`.

> La imagen NO va en la tabla (ver decisión de imagen más abajo).

### Empaque (catálogo — agregado 2026-12-18, migración `AgregaEmpaque`)
| Campo | Tipo | Notas |
|---|---|---|
| Id | int (PK) | |
| Nombre | string | ej. "caja de 6 macarons", "bolsa individual" |
| UnidadesPorEmpaque | int | cuántas unidades caben (6, 12, 24...) |
| Costo | decimal | precio de la caja/bolsa en sí |
| PorcentajeManejo | decimal | % extra por manejo/transporte (ej. 5 o 10) |

> La calculadora de costos calcula las **cajas completas** con `Ceiling(pax /
> UnidadesPorEmpaque)` y suma el empaque **después** de la ganancia (es solo
> recuperación, no ganancia). Por ahora **no se siembra en DbSeeder** (decisión
> de Jeison): se cargarán empaques reales cuando exista la UI.

### Categoria (catálogo)
| Campo | Tipo |
|---|---|
| Id | int (PK) |
| Nombre | string |

### Dificultad (catálogo)
| Campo | Tipo |
|---|---|
| Id | int (PK) |
| Nombre | string |

### Fuente (de dónde salió la receta: libro, internet, propia, URL)
| Campo | Tipo | Notas |
|---|---|---|
| Id | int (PK) | |
| RecetaId | int (FK → Receta) | una receta puede tener varias fuentes |
| Nombre | string | ej. "Libro Repostería Francesa", "Tía Mary" |
| TipoOrigen | string | Libro / Internet / Propia / Regalo |
| Url | string? | si salió de internet |

### RecetaIngrediente (tabla puente — UNA FILA POR INGREDIENTE)
| Campo | Tipo | Notas |
|---|---|---|
| Id | int (PK) | |
| FuenteId | int (FK → Fuente) | cada fuente tiene sus propias cantidades |
| IngredienteId | int (FK → Ingrediente) | |
| Cantidad | decimal | UNA cantidad (no List<decimal>) |
| UnidadId | int (FK → Unidad) | |
| Porcentaje | decimal | % dentro de la fórmula (baker's percentage) |

> ❌ Eliminado: `TotalReceta`, `TotalPorcentaje`, `TotalMateriaPrima`,
> `precio` como lista — todo eso se calcula en vivo con los precios vigentes.

### Ingrediente
| Campo | Tipo | Notas |
|---|---|---|
| Id | int (PK) | |
| Nombre | string | |
| CantidadPresentacion | decimal | cuánto trae la presentación en números (ej. 500) — **agregado 2026-12-18**, migración `AgregaPresentacionEstructurada` |
| UnidadPresentacionId | int (FK → Unidad) | unidad de la presentación (g, kg, ml, lt...) — **agregado 2026-12-18** |
| ValorPresentacion | decimal | precio de esa presentación |

> La presentación es **estructurada** (CantidadPresentacion + UnidadPresentacion)
> para la regla de 3 del costo: `costo por gramo = ValorPresentacion /
> gramos de la presentación`. El texto libre `Presentacion` fue **eliminado**
> (2026-12-20, migración `QuitaPresentacion`): la presentación se describe con
> CantidadPresentacion + UnidadPresentacion. Relación con Unidad: **restrict**
> (no se puede borrar una unidad que usa un ingrediente).

### PrecioReferencia (nuevo 2026-12-22, migración `AgregaPrecioReferencia`)
| Campo | Tipo | Notas |
|---|---|---|
| Id | int (PK) | |
| IngredienteId | int (FK → Ingrediente) | borrado en cascada (es el historial de precios del ingrediente) |
| Valor | decimal (18,2) | precio de la referencia |
| Tienda | string | ej. "D1", "Ara", "Jumbo", "Éxito", "Carulla" |
| Fecha | DateTime | cuándo se registró |
| Ciudad | string? | "Nacional" para precios de tiendas online |

> **Precios sin internet (decisión 2026-12-22):** el DbSeeder siembra 3-4
> referencias reales por ingrediente básico y guarda el **promedio** como
> `ValorPresentacion`. También **completa** ingredientes viejos que estén en
> ceros (Cantidad=0 y Valor=0 y sin referencias), pero **respeta** los que el
> usuario ya editó. La búsqueda por internet queda como puerta futura: cada
> usuario configura su propio proveedor/API key en la pantalla de Ajustes
> (guardada solo en el teléfono, nunca en el código ni GitHub).

### Unidad (catálogo)
| Campo | Tipo |
|---|---|
| Id | int (PK) |
| Nombre | string (g, kg, ml, L, taza, cucharada, oz, lb, und...) |

### ConversionUnidad (tabla de conversiones — faltaba en el Excel)
| Campo | Tipo | Notas |
|---|---|---|
| Id | int (PK) | |
| UnidadOrigenId | int (FK → Unidad) | ej. taza |
| UnidadDestinoId | int (FK → Unidad) | ej. ml |
| Factor | decimal | ej. 240 (1 taza = 240 ml) |

> La conversión es dirigida (taza→ml). Para invertir, el motor busca la
> inversa o compone conversiones pasando por una unidad base (g o ml).

### Proceso (pasos de la receta)
| Campo | Tipo | Notas |
|---|---|---|
| Id | int (PK) | |
| RecetaId | int (FK → Receta) | el proceso pertenece a la receta |
| Orden | int | para conservar el orden de los pasos |
| Descripcion | string | el paso en sí |

> ❌ Eliminado: `Proceso: list<string>` dentro de Receta (duplicaba la tabla).
> Si a futuro un paso necesita referirse a un componente específico
> (ej. "betún"), se agrega `RecetaIngredienteId (int?, FK)` nullable.

### Costo (cálculo por corrida de producción)
| Campo | Tipo | Notas |
|---|---|---|
| Id | int (PK) | |
| RecetaId | int (FK → Receta) | |
| Pax | int | unidades a producir |
| FechaCalculo | DateTime | histórico de cálculos |

Navegación: `List<ConceptoCosto>` (los renglones del cálculo).

### ConceptoCosto (renglón del costo: materia prima, merma, mano de obra, ganancia, empaque)
| Campo | Tipo | Notas |
|---|---|---|
| Id | int (PK) | |
| CostoId | int (FK → Costo) | |
| Concepto | string | nombre del renglón |
| Cantidad | decimal | valor del renglón |
| EsPorcentaje | bool | ¿Cantidad es un % (ganancia) o un valor fijo (mano de obra)? |

> Los totales (costo unidad, costo total pax, precio de venta sugerido) se
> calculan en vivo en Core. ❌ Eliminado: Total, Porcentaje guardados.

## 🖼️ Decisión pendiente: imágenes

| Opción | Pros | Contras |
|---|---|---|
| **A. Base64 en BD** | todo viaja junto en un solo archivo | BD pesada (foto 2 MB → ~2.7 MB), consultas lentas |
| **B. Ruta en BD + archivo en carpeta de la app** | BD liviana, rápido | hay que respaldar la carpeta junto con la BD |
| **C. Híbrido** | miniatura en BD + original en disco | más complejo |

Recomendación: **B** — guardar en `FileSystem.AppDataDirectory` (carpeta
privada de la app). La BD y las imágenes viven en el mismo sandbox: si se
desinstala la app, se pierden las dos cosas por igual, así que base64 no
da la seguridad extra que parece.

## Relaciones (resumen)

```
Receta 1─N Fuente 1─N RecetaIngrediente N─1 Ingrediente
Receta 1─N Proceso
Receta 1─N Costo 1─N ConceptoCosto
Receta N─1 Categoria
Receta N─1 Dificultad
Receta N─1 Empaque (opcional)
RecetaIngrediente N─1 Unidad
Ingrediente N─1 Unidad (UnidadPresentacion)
Ingrediente 1─N PrecioReferencia (cascade)
ConversionUnidad: Unidad → Unidad (con Factor)
```

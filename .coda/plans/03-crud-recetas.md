# 🗺️ Plan 03 — CRUD de recetas (núcleo del recetario)

> Estado: **Pendiente** · Prioridad: **Media** (después de persistencia)
> Módulo: `Recetario.App` + servicios

## Objetivo

Pantallas para crear, ver, editar y borrar recetas con sus ingredientes
cargados desde la BD (desplegables), fuentes y pasos.

## Pasos

1. **Servicios de aplicación** (en App o Core)
   - `ServicioRecetas`: CRUD con EF (crear receta con fuente + ingredientes +
     procesos en una transacción).
   - `ServicioCatalogos`: listar ingredientes/unidades/categorías para los selects.
2. **ViewModels** (MVVM, CommunityToolkit.Mvvm)
   - `ListaRecetasViewModel`: listado con búsqueda por nombre.
   - `DetalleRecetaViewModel`: receta + ingredientes + pasos + fuentes.
   - `EditarRecetaViewModel`: formulario con selects (ingrediente, unidad,
     categoría, dificultad), cantidad, %.
3. **Vistas XAML**
   - `ListaRecetasPage`: CollectionView con búsqueda.
   - `DetalleRecetaPage`: lectura + botón editar/eliminar.
   - `EditarRecetaPage`: Entry + Picker dinámicos por ingrediente.
4. **Validaciones**
   - Nombre obligatorio; PesoProducto > 0; cantidad > 0.
   - Al menos 1 ingrediente y 1 fuente para guardar.
5. **Navegación Shell**: rutas `recetas/detalle/:id`, `recetas/editar/:id`.

## Criterios de aceptación

- [ ] CRUD completo funcionando contra SQLite real.
- [ ] Ingredientes en desplegables (no texto libre).
- [ ] Validaciones con mensajes claros en español.
- [ ] Revisión de `revisor-codigo`: MVVM respetado, code-behind mínimo.

## Agentes involucrados

`revisor-codigo` (MVVM, modernidad) · `seguridad` (validación de entradas, path de imágenes)

-- ============================================================================
-- SEMILLA: Receta "Barras de granola de arroz soplado con naranja confitada"
-- ============================================================================
-- BD objetivo: SQLite (la misma que usa la app via EF Core, migración Inicial).
--
-- Receta real probada por Jeison (2026-12-17). Lote total: 570 g.
-- El ligante es miel + sirope del confitado de naranja reducido a punto de
-- bola blanda (112-115 °C): aprovecha el sabor de la naranja y aporta
-- azúcares invertidos que evitan la cristalización.
--
-- Es IDEMPOTENTE: cada bloque revisa si el dato ya existe antes de insertar
-- (misma estrategia que DbSeeder.cs). Se puede ejecutar varias veces.
--
-- NOTA: los ValorPresentacion de los ingredientes quedan en 0 a propósito:
-- se actualizan con los precios reales de mercado cuando Jeison los tenga.
-- ============================================================================

BEGIN;

-- ----------------------------------------------------------------------------
-- 0. CATÁLOGOS MÍNIMOS (por si la BD es nueva y DbSeeder no ha corrido).
--    Idempotente: solo inserta lo que falte.
-- ----------------------------------------------------------------------------
INSERT INTO UnidadesMedida (Nombre)
SELECT 'gr' WHERE NOT EXISTS (SELECT 1 FROM UnidadesMedida WHERE Nombre = 'gr');

INSERT INTO Categorias (Nombre)
SELECT 'Otros' WHERE NOT EXISTS (SELECT 1 FROM Categorias WHERE Nombre = 'Otros');

INSERT INTO Dificultades (Nombre)
SELECT 'Fácil' WHERE NOT EXISTS (SELECT 1 FROM Dificultades WHERE Nombre = 'Fácil');

-- ----------------------------------------------------------------------------
-- 1. INGREDIENTES (catálogo)
--    Se insertan solo si no existen (el catálogo es compartido entre recetas).
-- ----------------------------------------------------------------------------
INSERT INTO Ingredientes (Nombre, Presentacion, ValorPresentacion)
SELECT 'Arroz soplado', 'bolsa 250 g', 0
WHERE NOT EXISTS (SELECT 1 FROM Ingredientes WHERE Nombre = 'Arroz soplado');

INSERT INTO Ingredientes (Nombre, Presentacion, ValorPresentacion)
SELECT 'Frutos secos mixtos', 'mezcla maní/almendra/nuez', 0
WHERE NOT EXISTS (SELECT 1 FROM Ingredientes WHERE Nombre = 'Frutos secos mixtos');

INSERT INTO Ingredientes (Nombre, Presentacion, ValorPresentacion)
SELECT 'Chocolate Santillana', 'monedas', 0
WHERE NOT EXISTS (SELECT 1 FROM Ingredientes WHERE Nombre = 'Chocolate Santillana');

INSERT INTO Ingredientes (Nombre, Presentacion, ValorPresentacion)
SELECT 'Naranja confitada', 'elaboración propia', 0
WHERE NOT EXISTS (SELECT 1 FROM Ingredientes WHERE Nombre = 'Naranja confitada');

INSERT INTO Ingredientes (Nombre, Presentacion, ValorPresentacion)
SELECT 'Miel', 'frasco 500 g', 0
WHERE NOT EXISTS (SELECT 1 FROM Ingredientes WHERE Nombre = 'Miel');

-- El sirope es el líquido del confitado, reducido a punto de bola blanda.
-- No se compra: se registra para que el cálculo de costos lo tenga en cuenta.
INSERT INTO Ingredientes (Nombre, Presentacion, ValorPresentacion)
SELECT 'Sirope de confitado de naranja', 'subproducto del confitado', 0
WHERE NOT EXISTS (SELECT 1 FROM Ingredientes WHERE Nombre = 'Sirope de confitado de naranja');

-- ----------------------------------------------------------------------------
-- 2. RECETA
--    PesoProducto = 30 g por unidad (molde de silicona individual).
--    Rinde ~19 unidades con el lote de 570 g.
-- ----------------------------------------------------------------------------
INSERT INTO Recetas (Nombre, Descripcion, PesoProducto, CategoriaId, DificultadId, RequiereEmpaque, CostoEmpaque, FechaCreacion)
SELECT 'Barras de granola de arroz soplado con naranja confitada',
       'Barras individuales en molde de silicona: arroz soplado, frutos secos tostados, chocolate Santillana y cáscara de naranja confitada. Ligante de miel + sirope del confitado reducido a punto de bola blanda.',
       30.00,
       (SELECT Id FROM Categorias WHERE Nombre = 'Otros'),
       (SELECT Id FROM Dificultades WHERE Nombre = 'Fácil'),
       0,
       NULL,
       datetime('now')
WHERE NOT EXISTS (
    SELECT 1 FROM Recetas
    WHERE Nombre = 'Barras de granola de arroz soplado con naranja confitada'
);

-- ----------------------------------------------------------------------------
-- 3. FUENTE
--    Formulación propia: partió de recetas de internet, pero se ajustó con
--    lo que había en despensa y pruebas de Jeison.
-- ----------------------------------------------------------------------------
INSERT INTO Fuentes (RecetaId, Nombre, TipoOrigen, Url)
SELECT r.Id, 'Formulación propia (ajustada en casa)', 'Propia', NULL
FROM Recetas r
WHERE r.Nombre = 'Barras de granola de arroz soplado con naranja confitada'
  AND NOT EXISTS (
    SELECT 1 FROM Fuentes f
    WHERE f.RecetaId = r.Id AND f.Nombre = 'Formulación propia (ajustada en casa)'
);

-- ----------------------------------------------------------------------------
-- 4. INGREDIENTES DE LA RECETA (RecetasIngredientes)
--    Cantidad en gramos del lote real (570 g) y Porcentaje sobre el total.
--    Los porcentajes suman 100.00.
-- ----------------------------------------------------------------------------
INSERT INTO RecetasIngredientes (FuenteId, IngredienteId, Cantidad, UnidadId, Porcentaje)
SELECT fu.Id, ing.Id, 200.00, un.Id, 35.09
FROM Fuentes fu, Ingredientes ing, UnidadesMedida un
WHERE fu.RecetaId = (SELECT Id FROM Recetas WHERE Nombre = 'Barras de granola de arroz soplado con naranja confitada')
  AND fu.Nombre = 'Formulación propia (ajustada en casa)'
  AND ing.Nombre = 'Arroz soplado'
  AND un.Nombre = 'gr'
  AND NOT EXISTS (SELECT 1 FROM RecetasIngredientes ri WHERE ri.FuenteId = fu.Id AND ri.IngredienteId = ing.Id);

INSERT INTO RecetasIngredientes (FuenteId, IngredienteId, Cantidad, UnidadId, Porcentaje)
SELECT fu.Id, ing.Id, 120.00, un.Id, 21.05
FROM Fuentes fu, Ingredientes ing, UnidadesMedida un
WHERE fu.RecetaId = (SELECT Id FROM Recetas WHERE Nombre = 'Barras de granola de arroz soplado con naranja confitada')
  AND fu.Nombre = 'Formulación propia (ajustada en casa)'
  AND ing.Nombre = 'Frutos secos mixtos'
  AND un.Nombre = 'gr'
  AND NOT EXISTS (SELECT 1 FROM RecetasIngredientes ri WHERE ri.FuenteId = fu.Id AND ri.IngredienteId = ing.Id);

INSERT INTO RecetasIngredientes (FuenteId, IngredienteId, Cantidad, UnidadId, Porcentaje)
SELECT fu.Id, ing.Id, 80.00, un.Id, 14.04
FROM Fuentes fu, Ingredientes ing, UnidadesMedida un
WHERE fu.RecetaId = (SELECT Id FROM Recetas WHERE Nombre = 'Barras de granola de arroz soplado con naranja confitada')
  AND fu.Nombre = 'Formulación propia (ajustada en casa)'
  AND ing.Nombre = 'Chocolate Santillana'
  AND un.Nombre = 'gr'
  AND NOT EXISTS (SELECT 1 FROM RecetasIngredientes ri WHERE ri.FuenteId = fu.Id AND ri.IngredienteId = ing.Id);

INSERT INTO RecetasIngredientes (FuenteId, IngredienteId, Cantidad, UnidadId, Porcentaje)
SELECT fu.Id, ing.Id, 50.00, un.Id, 8.77
FROM Fuentes fu, Ingredientes ing, UnidadesMedida un
WHERE fu.RecetaId = (SELECT Id FROM Recetas WHERE Nombre = 'Barras de granola de arroz soplado con naranja confitada')
  AND fu.Nombre = 'Formulación propia (ajustada en casa)'
  AND ing.Nombre = 'Naranja confitada'
  AND un.Nombre = 'gr'
  AND NOT EXISTS (SELECT 1 FROM RecetasIngredientes ri WHERE ri.FuenteId = fu.Id AND ri.IngredienteId = ing.Id);

INSERT INTO RecetasIngredientes (FuenteId, IngredienteId, Cantidad, UnidadId, Porcentaje)
SELECT fu.Id, ing.Id, 70.00, un.Id, 12.28
FROM Fuentes fu, Ingredientes ing, UnidadesMedida un
WHERE fu.RecetaId = (SELECT Id FROM Recetas WHERE Nombre = 'Barras de granola de arroz soplado con naranja confitada')
  AND fu.Nombre = 'Formulación propia (ajustada en casa)'
  AND ing.Nombre = 'Miel'
  AND un.Nombre = 'gr'
  AND NOT EXISTS (SELECT 1 FROM RecetasIngredientes ri WHERE ri.FuenteId = fu.Id AND ri.IngredienteId = ing.Id);

INSERT INTO RecetasIngredientes (FuenteId, IngredienteId, Cantidad, UnidadId, Porcentaje)
SELECT fu.Id, ing.Id, 50.00, un.Id, 8.77
FROM Fuentes fu, Ingredientes ing, UnidadesMedida un
WHERE fu.RecetaId = (SELECT Id FROM Recetas WHERE Nombre = 'Barras de granola de arroz soplado con naranja confitada')
  AND fu.Nombre = 'Formulación propia (ajustada en casa)'
  AND ing.Nombre = 'Sirope de confitado de naranja'
  AND un.Nombre = 'gr'
  AND NOT EXISTS (SELECT 1 FROM RecetasIngredientes ri WHERE ri.FuenteId = fu.Id AND ri.IngredienteId = ing.Id);

-- ----------------------------------------------------------------------------
-- 5. PROCESO (pasos en orden)
-- ----------------------------------------------------------------------------
INSERT INTO Procesos (RecetaId, Orden, Descripcion)
SELECT r.Id, 1, 'Tostar los frutos secos 5-8 min a 160 °C y picarlos. El arroz soplado va sin tostar.'
FROM Recetas r
WHERE r.Nombre = 'Barras de granola de arroz soplado con naranja confitada'
  AND NOT EXISTS (SELECT 1 FROM Procesos p WHERE p.RecetaId = r.Id AND p.Orden = 1);

INSERT INTO Procesos (RecetaId, Orden, Descripcion)
SELECT r.Id, 2, 'Escurrir la naranja confitada (reservar el sirope) y cortarla en cubos de 3-5 mm.'
FROM Recetas r
WHERE r.Nombre = 'Barras de granola de arroz soplado con naranja confitada'
  AND NOT EXISTS (SELECT 1 FROM Procesos p WHERE p.RecetaId = r.Id AND p.Orden = 2);

INSERT INTO Procesos (RecetaId, Orden, Descripcion)
SELECT r.Id, 3, 'Reducir el sirope del confitado a punto de bola blanda (112-115 °C).'
FROM Recetas r
WHERE r.Nombre = 'Barras de granola de arroz soplado con naranja confitada'
  AND NOT EXISTS (SELECT 1 FROM Procesos p WHERE p.RecetaId = r.Id AND p.Orden = 3);

INSERT INTO Procesos (RecetaId, Orden, Descripcion)
SELECT r.Id, 4, 'A fuego bajo, integrar la miel al sirope reducido hasta homogeneizar; no hervir fuerte.'
FROM Recetas r
WHERE r.Nombre = 'Barras de granola de arroz soplado con naranja confitada'
  AND NOT EXISTS (SELECT 1 FROM Procesos p WHERE p.RecetaId = r.Id AND p.Orden = 4);

INSERT INTO Procesos (RecetaId, Orden, Descripcion)
SELECT r.Id, 5, 'Verter el ligante caliente sobre los secos, mezclar bien y dejar entibiar 2-3 minutos.'
FROM Recetas r
WHERE r.Nombre = 'Barras de granola de arroz soplado con naranja confitada'
  AND NOT EXISTS (SELECT 1 FROM Procesos p WHERE p.RecetaId = r.Id AND p.Orden = 5);

INSERT INTO Procesos (RecetaId, Orden, Descripcion)
SELECT r.Id, 6, 'Agregar el chocolate picado y la naranja confitada; mezclar para distribuir.'
FROM Recetas r
WHERE r.Nombre = 'Barras de granola de arroz soplado con naranja confitada'
  AND NOT EXISTS (SELECT 1 FROM Procesos p WHERE p.RecetaId = r.Id AND p.Orden = 6);

INSERT INTO Procesos (RecetaId, Orden, Descripcion)
SELECT r.Id, 7, 'Llenar las cavidades del molde de silicona y prensar muy fuerte con el fondo de un vaso.'
FROM Recetas r
WHERE r.Nombre = 'Barras de granola de arroz soplado con naranja confitada'
  AND NOT EXISTS (SELECT 1 FROM Procesos p WHERE p.RecetaId = r.Id AND p.Orden = 7);

INSERT INTO Procesos (RecetaId, Orden, Descripcion)
SELECT r.Id, 8, 'Refrigerar mínimo 2 horas antes de desmoldar. Conservar en nevera en recipiente cerrado.'
FROM Recetas r
WHERE r.Nombre = 'Barras de granola de arroz soplado con naranja confitada'
  AND NOT EXISTS (SELECT 1 FROM Procesos p WHERE p.RecetaId = r.Id AND p.Orden = 8);

COMMIT;

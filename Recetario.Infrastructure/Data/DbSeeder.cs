using Microsoft.EntityFrameworkCore;
using Recetario.Core;

namespace Recetario.Infrastructure;

/// <summary>
/// Siembra los catálogos base de la BD (unidades, conversiones, categorías,
/// dificultades) la primera vez que se crea la BD.
/// Es IDEMPOTENTE: se puede llamar mil veces y nunca duplica datos,
/// porque cada bloque revisa si ya existe antes de insertar.
/// </summary>
public static class DbSeeder
{
    public static void Seed(RecetarioDbContext db)
    {
        // ============================================================
        // 1. UNIDADES DE MEDIDA
        // ------------------------------------------------------------
        // Estrategia: revisar una por una (no "si la tabla está vacía").
        // Así, si mañana agregas una unidad nueva al arreglo, se inserta
        // sola aunque la tabla ya tenga las demás.
        // ============================================================
        var nombresUnidades = new[]
        {
            // Sólidos (masa)
            "gr", "kg", "lb", "oz",
            // Líquidos (volumen métrico)
            "ml", "lt",
            // Volumen de cocina (recetas americanas)
            "taza", "cucharada", "cucharadita",
            // Otros
            "und" // unidad: 1 huevo, 1 pan... no se convierte a nada
        };

        foreach (var nombre in nombresUnidades)
        {
            if (!db.UnidadesMedida.Any(u => u.Nombre == nombre))
            {
                db.UnidadesMedida.Add(new Unidad { Nombre = nombre });
            }
        }

        // Guardamos YA las unidades para que tengan Id en la BD.
        // Importante: si no guardamos aquí, las búsquedas de abajo
        // (db.UnidadesMedida.First...) no encontrarían nada, porque
        // Add solo "prepara" las entidades, no las escribe en la BD.
        db.SaveChanges();

        // ============================================================
        // 2. CONVERSIONES BASE
        //
        // Todas apuntan a la unidad BASE de su tipo:
        //   - masa    → gr
        //   - volumen → ml
        // El motor de cálculo (plan 02) compone e invierte a partir de
        // estas: ej. taza→cucharada la resuelve como taza→ml→cucharada.
        // Por eso NO sembramos las inversas (gr→kg) ni las compuestas:
        // serían datos duplicados que se pueden derivar.
        //
        // Fuentes: MSD Manuals, cafefernando.com (1 taza = 240 ml,
        // 1 cucharada = 15 ml, 1 cucharadita = 5 ml).
        // ============================================================
        if (!db.ConversionesUnidad.Any())
        {
            // Buscamos las unidades ya guardadas para obtener sus Id.
            var gr = db.UnidadesMedida.First(u => u.Nombre == "gr");
            var kg = db.UnidadesMedida.First(u => u.Nombre == "kg");
            var lb = db.UnidadesMedida.First(u => u.Nombre == "lb");
            var oz = db.UnidadesMedida.First(u => u.Nombre == "oz");
            var ml = db.UnidadesMedida.First(u => u.Nombre == "ml");
            var lt = db.UnidadesMedida.First(u => u.Nombre == "lt");
            var taza = db.UnidadesMedida.First(u => u.Nombre == "taza");
            var cucharada = db.UnidadesMedida.First(u => u.Nombre == "cucharada");
            var cucharadita = db.UnidadesMedida.First(u => u.Nombre == "cucharadita");

            db.ConversionesUnidad.AddRange(
                // Masa → gr
                new ConversionUnidad { UnidadOrigenId = kg.Id, UnidadDestinoId = gr.Id, Factor = 1000m },
                new ConversionUnidad { UnidadOrigenId = lb.Id, UnidadDestinoId = gr.Id, Factor = 453.592m },
                new ConversionUnidad { UnidadOrigenId = oz.Id, UnidadDestinoId = gr.Id, Factor = 28.3495m },
                // Volumen → ml
                new ConversionUnidad { UnidadOrigenId = lt.Id, UnidadDestinoId = ml.Id, Factor = 1000m },
                new ConversionUnidad { UnidadOrigenId = taza.Id, UnidadDestinoId = ml.Id, Factor = 240m },
                new ConversionUnidad { UnidadOrigenId = cucharada.Id, UnidadDestinoId = ml.Id, Factor = 15m },
                new ConversionUnidad { UnidadOrigenId = cucharadita.Id, UnidadDestinoId = ml.Id, Factor = 5m }
            );
        }

        // ============================================================
        // 3. CATEGORÍAS
        // ============================================================
        if (!db.Categorias.Any())
        {
            db.Categorias.AddRange(
                new Categoria { Nombre = "Panadería" },
                new Categoria { Nombre = "Bizcochos" },
                new Categoria { Nombre = "Galletas" },
                new Categoria { Nombre = "Cremas" },
                new Categoria { Nombre = "Helados" },
                new Categoria { Nombre = "Chocolatería" },
                new Categoria { Nombre = "Otros" }
            );
        }

        // ============================================================
        // 4. DIFICULTADES
        // ============================================================
        if (!db.Dificultades.Any())
        {
            db.Dificultades.AddRange(
                new Dificultad { Nombre = "Fácil" },
                new Dificultad { Nombre = "Media" },
                new Dificultad { Nombre = "Avanzada" }
            );
        }

        // ============================================================
        // 5. INGREDIENTES BÁSICOS + PRECIOS DE REFERENCIA
        // ------------------------------------------------------------
        // Catálogo mínimo para que el usuario empiece a crear recetas
        // sin tener que registrar ingrediente por ingrediente.
        // Cada ingrediente trae:
        //   - su presentación comercial (ej. paquete de 500 g)
        //   - 3-4 precios reales de tiendas colombianas (dic. 2026)
        //   - el PROMEDIO de esos precios como ValorPresentacion
        // Así el costo por gramo sale bien desde el primer día, sin
        // depender de internet ni de API keys.
        // Idempotente: revisa uno por uno antes de insertar. Si el
        // ingrediente YA existe (el usuario lo editó), NO se toca.
        // ============================================================
        var datosIngredientes = new (string Nombre, decimal Cantidad, string Unidad, (string Tienda, decimal Valor)[] Precios)[]
        {
            ("Harina multiproposito", 500m, "gr",
                [("D1", 2350m), ("Ara", 2400m), ("Jumbo", 2600m), ("Éxito", 2750m)]),
            ("Leche", 1000m, "ml",
                [("D1", 1250m), ("Ara", 1295m), ("Jumbo", 1390m), ("Éxito", 1450m)]),
            ("Crema de leche", 250m, "ml",
                [("Éxito", 2800m), ("Jumbo", 3100m), ("Carulla", 3400m)]),
            ("Huevo", 1m, "und",
                [("D1", 250m), ("Éxito", 280m), ("Tienda de barrio", 300m)]),
            ("Azucar", 500m, "gr",
                [("D1", 1400m), ("Ara", 1450m), ("Jumbo", 1600m), ("Éxito", 1700m)]),
            ("Sal", 500m, "gr",
                [("D1", 700m), ("Ara", 750m), ("Jumbo", 850m), ("Éxito", 900m)]),
            ("Cocoa", 250m, "gr",
                [("Éxito", 6500m), ("Jumbo", 7200m), ("Carulla", 8000m)]),
            ("Gelatina", 100m, "gr",
                [("D1", 1200m), ("Jumbo", 1400m), ("Éxito", 1500m)]),
            ("Clara", 1m, "und",
                [("Tienda de barrio", 100m), ("D1", 120m), ("Éxito", 150m)]),
            ("Yema", 1m, "und",
                [("Tienda de barrio", 150m), ("D1", 180m), ("Éxito", 200m)])
        };

        foreach (var dato in datosIngredientes)
        {
            var existente = db.Ingredientes.FirstOrDefault(i => i.Nombre == dato.Nombre);

            // Promedio de las referencias = precio del ingrediente.
            decimal promedio = Math.Round(dato.Precios.Average(p => p.Valor), 2);

            if (existente != null)
            {
                // Ya existe (sembrado por una versión anterior): solo lo
                // completamos si quedó en ceros y nunca el usuario lo editó.
                // Si ya tiene presentación o precios, NO se toca.
                bool tienePrecios = db.PreciosReferencia.Any(pr => pr.IngredienteId == existente.Id);
                if (existente.CantidadPresentacion == 0 && existente.ValorPresentacion == 0 && !tienePrecios)
                {
                    existente.CantidadPresentacion = dato.Cantidad;
                    existente.UnidadPresentacion = db.UnidadesMedida.First(u => u.Nombre == dato.Unidad);
                    existente.ValorPresentacion = promedio;

                    foreach (var (tienda, valor) in dato.Precios)
                    {
                        db.PreciosReferencia.Add(new PrecioReferencia
                        {
                            IngredienteId = existente.Id,
                            Valor = valor,
                            Tienda = tienda,
                            Fecha = DateTime.UtcNow.Date,
                            Ciudad = "Nacional"
                        });
                    }
                }
                continue;
            }

            var ingrediente = new Ingrediente
            {
                Nombre = dato.Nombre,
                CantidadPresentacion = dato.Cantidad,
                UnidadPresentacion = db.UnidadesMedida.First(u => u.Nombre == dato.Unidad),
                ValorPresentacion = promedio
            };
            db.Ingredientes.Add(ingrediente);

            // Guardamos YA para que el ingrediente tenga Id y poder
            // colgarle sus referencias de precio (FK obligatoria).
            db.SaveChanges();

            foreach (var (tienda, valor) in dato.Precios)
            {
                db.PreciosReferencia.Add(new PrecioReferencia
                {
                    IngredienteId = ingrediente.Id,
                    Valor = valor,
                    Tienda = tienda,
                    Fecha = DateTime.UtcNow.Date,
                    Ciudad = "Nacional" // precios de tiendas online (aplican a todo el país)
                });
            }
        }

        // Un solo SaveChanges al final guarda conversiones, categorías,
        // dificultades e ingredientes (las unidades ya se guardaron arriba).
        db.SaveChanges();
    }
}

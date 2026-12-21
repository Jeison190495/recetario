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
        // 5. INGREDIENTES BÁSICOS
        // ------------------------------------------------------------
        // Catálogo mínimo para que el usuario empiece a crear recetas
        // sin tener que registrar ingrediente por ingrediente.
        // Idempotente: revisa uno por uno antes de insertar.
        // ============================================================
        var nombresIngredientes = new[]
        {
            "Harina multiproposito", "Leche", "Crema de leche", "Huevo",
            "Azucar", "Sal", "Cocoa", "Gelatina", "Clara", "Yema"
        };

        // Unidad de presentación por defecto: "gr" (ya existe porque se
        // guardó en el paso 1). Sin esto, UnidadPresentacionId queda en 0
        // y la FK obligatoria revienta el SaveChanges.
        var unidadGr = db.UnidadesMedida.First(u => u.Nombre == "gr");

        foreach (var nombre in nombresIngredientes)
        {
            if (!db.Ingredientes.Any(i => i.Nombre == nombre))
            {
                db.Ingredientes.Add(new Ingrediente
                {
                    Nombre = nombre,
                    UnidadPresentacion = unidadGr
                });
            }
        }

        // Un solo SaveChanges al final guarda conversiones, categorías,
        // dificultades e ingredientes (las unidades ya se guardaron arriba).
        db.SaveChanges();
    }
}

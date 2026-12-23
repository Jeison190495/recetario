using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Diagnostics;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Recetario.App.Servicios;
using Recetario.Core;
using Recetario.Core.Calculo;
using Recetario.Infrastructure;

namespace Recetario.App.ViewModels;

/// <summary>
/// Detalle de una receta (solo lectura) con botones editar / eliminar.
/// Recibe el Id desde la navegación (QueryProperty) y carga la receta completa.
/// </summary>
[QueryProperty(nameof(RecetaId), "id")]
public partial class DetalleRecetaViewModel : ViewModelBase
{
    private readonly ServicioRecetas servicioRecetas;
    private readonly ServicioFormulas servicioFormulas;
    private readonly RecetarioDbContextOptionsFactory fabricaDb;

    /// <summary>
    /// Motor de costos. Se arma perezosamente (lazy) con el ConversionService
    /// del catálogo y la unidad gramo, igual que hace ServicioFormulas en MauiProgram.
    /// </summary>
    private CalculadoraCostos? calculadoraCostos;

    private CalculadoraCostos Calculadora
    {
        get
        {
            if (calculadoraCostos == null)
            {
                // Fábrica inyectada por DI (tiene la ruta correcta de la BD);
                // crear una nueva aquí apuntaba a una ruta vacía → SQLite Error 14.
                using RecetarioDbContext db = fabricaDb.CreateDbContext();
                List<ConversionUnidad> conversiones = db.ConversionesUnidad
                    .Include(c => c.UnidadOrigen)
                    .Include(c => c.UnidadDestino)
                    .AsNoTracking()
                    .ToList();
                Unidad gramo = db.UnidadesMedida.First(u => u.Nombre == "gr");
                calculadoraCostos = new CalculadoraCostos(new ConversionService(conversiones), gramo);
            }
            return calculadoraCostos;
        }
    }

    // ============================================================
    // PROPIEDADES QUE LA PANTALLA MUESTRA
    // ============================================================

    /// <summary>Id que llega por navegación (?id=5). Al asignarse, dispara CargarRecetaCommand.</summary>
    [ObservableProperty]
    private int recetaId;

    /// <summary>
    /// Al cambiar Fuentes hay que avisarle a la UI: NombresFuentes y
    /// MostrarSelectorFuentes son propiedades calculadas y no se repintan solas
    /// (por eso el Picker salía vacío aunque hubiera fuentes).
    /// </summary>
    partial void OnFuentesChanged(List<Fuente> value)
    {
        OnPropertyChanged(nameof(NombresFuentes));
        OnPropertyChanged(nameof(MostrarSelectorFuentes));
        OnPropertyChanged(nameof(SinFuentes));
    }

    [ObservableProperty]
    private Receta? receta;

    /// <summary>Texto de cabecera: nombre + categoría + dificultad.</summary>
    [ObservableProperty]
    private string titulo = string.Empty;

    [ObservableProperty]
    private string descripcion = string.Empty;

    [ObservableProperty]
    private string pesoProducto = string.Empty;

    /// <summary>Ingredientes agrupados por fuente (una sección por libro/origen).</summary>
    [ObservableProperty]
    private List<Fuente> fuentes = [];

    /// <summary>
    /// Fuentes con su flag de selección (para la tabla comparativa).
    /// Por defecto TODAS vienen seleccionadas; el usuario destilda las que no
    /// quiere ver. Con una sola marcada, la tabla se ve como tabla normal.
    /// </summary>
    [ObservableProperty]
    private List<FuenteSeleccionVista> fuentesSeleccion = [];

    /// <summary>Si hay más de una fuente, se muestra el selector; con 1 sola no hace falta.</summary>
    public bool MostrarSelectorFuentes => Fuentes.Count > 1;

    /// <summary>True si la receta no tiene ninguna fuente (para el aviso en pantalla).</summary>
    public bool SinFuentes => Fuentes.Count == 0;

    /// <summary>Nombres de las fuentes para el picker (modo normal).</summary>
    public List<string> NombresFuentes => Fuentes.Select(f => f.Nombre).ToList();

    /// <summary>
    /// Toggle "VS": apagado = ver UNA fuente (picker); encendido = comparar
    /// varias fuentes lado a lado (checkboxes ☑/☐).
    /// "VS" = comparar recetas de diferentes fuentes lado a lado.
    /// </summary>
    [ObservableProperty]
    private bool modoComparar;

    /// <summary>Índice de la fuente elegida en el picker (modo normal).</summary>
    [ObservableProperty]
    private int indiceFuenteUnica;

    /// <summary>Al cambiar la fuente del picker (modo normal), refresca las tablas.</summary>
    partial void OnIndiceFuenteUnicaChanged(int value) => RefrescarTablas();

    /// <summary>Al cambiar el toggle VS, refresca las tablas.</summary>
    partial void OnModoCompararChanged(bool value) => RefrescarTablas();

    /// <summary>Comando de los checkboxes (modo VS): alterna la fuente y regenera las tablas.</summary>
    [RelayCommand]
    private void AlternarFuente(FuenteSeleccionVista? seleccion)
    {
        if (seleccion == null)
        {
            return;
        }

        // El toggle real lo hacemos aquí: Incluida es [ObservableProperty],
        // así que al cambiar se repinta la marca ☑/☐ sola.
        seleccion.Incluida = !seleccion.Incluida;
        RefrescarTablas();
    }

    /// <summary>Fuentes visibles según el modo: 1 (picker) o las marcadas (VS).</summary>
    private List<Fuente> FuentesVisibles()
    {
        if (Fuentes.Count == 0)
        {
            return [];
        }

        if (!ModoComparar)
        {
            return [Fuentes[Math.Clamp(IndiceFuenteUnica, 0, Fuentes.Count - 1)]];
        }

        return FuentesSeleccion
            .Where(s => s.Incluida && s.Fuente != null)
            .Select(s => s.Fuente!)
            .ToList();
    }

    /// <summary>
    /// Tabla comparativa de ingredientes: fila 0 = encabezado (nombres de
    /// fuentes), resto = un ingrediente por fila con su valor en cada fuente.
    /// </summary>
    [ObservableProperty]
    private List<FilaComparativaVista> tablaIngredientes = [];

    [ObservableProperty]
    private List<Proceso> procesos = [];

    // ============================================================
    // FÓRMULAS (toggle Panadero / Pastelero)
    // ============================================================

    /// <summary>
    /// Fórmula por fuente, ya calculada según la vista activa.
    /// Vacía = no se ha calculado nada todavía (el usuario no tocó el toggle).
    /// </summary>
    [ObservableProperty]
    private List<FormulaFuenteVista> formulas = [];

    /// <summary>
    /// Vista activa: "Panadero" (% sobre el primer ingrediente) o "Pastelero"
    /// (% del total). El Picker de la pantalla se llena con estos dos textos.
    /// </summary>
    public List<string> VistasDisponibles { get; } = ["Panadero 🍞", "Pastelero 🎂"];

    /// <summary>Índice seleccionado en el picker; al cambiar, recalcula.</summary>
    [ObservableProperty]
    private int indiceVistaSeleccionada;

    /// <summary>Al cambiar el toggle, refresca las tablas (fórmula + comparativa).</summary>
    partial void OnIndiceVistaSeleccionadaChanged(int value)
    {
        RefrescarTablas();
    }

    /// <summary>
    /// Tabla de fórmula: fila 0 = encabezado (Peso/% o nombres de fuentes),
    /// resto = un ingrediente por fila con peso y porcentaje.
    /// </summary>
    [ObservableProperty]
    private List<FilaComparativaVista> tablaFormula = [];

    /// <summary>
    /// Aviso visible cuando alguna fuente no se pudo calcular (datos
    /// incompletos, conversión inexistente...). Vacío = todo bien.
    /// </summary>
    [ObservableProperty]
    private string avisoFormulas = string.Empty;

    // ============================================================
    // REFORMULACIÓN (escalar la fórmula a un peso objetivo)
    // ============================================================

    /// <summary>
    /// Peso total objetivo de la corrida en gramos (texto del Entry).
    /// Ej.: 15 pax × 56.6 g = 849 g. Vacío = la tabla escalada no aparece.
    /// </summary>
    [ObservableProperty]
    private string pesoObjetivoTexto = string.Empty;

    /// <summary>
    /// Error de parseo/cálculo del escalado. Vacío = todo bien.
    /// </summary>
    [ObservableProperty]
    private string errorEscalado = string.Empty;

    /// <summary>
    /// Tabla con los gramajes escalados al peso objetivo:
    /// fila 0 = encabezado (Ingrediente | Nuevo peso (g)), resto = ingredientes.
    /// </summary>
    [ObservableProperty]
    private List<FilaComparativaVista> tablaEscalada = [];

    /// <summary>
    /// Botón "Escalar fórmula": parsea el peso objetivo y calcula los
    /// gramajes nuevos con ServicioFormulas.Escalar sobre las fuentes visibles.
    /// Errores en pantalla (ErrorEscalado), nunca tumba la app.
    /// </summary>
    [RelayCommand]
    private void EscalarFormula()
    {
        ErrorEscalado = string.Empty;

        if (!TryParseDecimal(PesoObjetivoTexto, out decimal pesoObjetivo) || pesoObjetivo <= 0)
        {
            ErrorEscalado = "El peso objetivo debe ser un número mayor que cero (en gramos).";
            TablaEscalada = [];
            return;
        }

        List<Fuente> fuentes = FuentesVisibles();
        if (fuentes.Count == 0)
        {
            ErrorEscalado = "Selecciona una fuente primero.";
            TablaEscalada = [];
            return;
        }

        try
        {
            // Con una sola fuente (o la primera visible) se escala directo;
            // en modo VS se escala cada fuente incluida y se muestran en columnas.
            List<(string Nombre, List<RenglonFormula> Renglones)> escaladas = new List<(string, List<RenglonFormula>)>();
            foreach (Fuente fuente in fuentes)
            {
                try
                {
                    List<RenglonFormula> renglones = servicioFormulas.Escalar(fuente, pesoObjetivo);
                    escaladas.Add((fuente.Nombre, renglones));
                }
                catch (Exception ex)
                {
                    // Misma tolerancia que las fórmulas: una fuente con datos
                    // incompletos se avisa, no tumba el cálculo de las demás.
                    ErrorEscalado = $"⚠️ La fuente '{fuente.Nombre}' no se pudo escalar: {ex.Message}";
                }
            }

            if (escaladas.Count == 0)
            {
                TablaEscalada = [];
                return;
            }

            TablaEscalada = ConstruirTablaEscalada(escaladas);
        }
        catch (Exception ex)
        {
            ErrorEscalado = ex.Message;
            TablaEscalada = [];
        }
    }

    /// <summary>
    /// Arma la tabla de gramajes escalados: Ingrediente | peso nuevo (una
    /// fuente) o Ingrediente | F1: peso | F2: peso (varias fuentes).
    /// </summary>
    private List<FilaComparativaVista> ConstruirTablaEscalada(List<(string Nombre, List<RenglonFormula> Renglones)> escaladas)
    {
        List<FilaComparativaVista> tabla = new List<FilaComparativaVista>();

        // Encabezado: con una fuente "Ingrediente | Nuevo peso (g)";
        // con varias, el nombre de cada fuente.
        List<string> encabezado = new List<string> { escaladas.Count == 1 ? "Nuevo peso (g)" : escaladas[0].Nombre };
        if (escaladas.Count > 1)
        {
            encabezado.Add(escaladas[1].Nombre);
        }
        tabla.Add(new FilaComparativaVista { EsEncabezado = true, PrimeraColumna = "Ingrediente", Valores = encabezado });

        // Union de nombres de ingredientes (las fuentes pueden diferir).
        List<string> nombres = escaladas
            .SelectMany(e => e.Renglones)
            .Select(r => r.NombreIngrediente)
            .Distinct()
            .ToList();

        foreach (string nombre in nombres)
        {
            List<string> valores = new List<string>();
            foreach ((string nombreFuente, List<RenglonFormula> renglones) in escaladas)
            {
                RenglonFormula? renglon = renglones.FirstOrDefault(r => r.NombreIngrediente == nombre);
                valores.Add(renglon == null
                    ? string.Empty
                    : renglon.Gramos.ToString("0.##"));
            }

            tabla.Add(new FilaComparativaVista
            {
                EsEncabezado = false,
                PrimeraColumna = nombre,
                Valores = valores
            });
        }

        return tabla;
    }

    // ============================================================
    // COSTOS
    // ============================================================

    /// <summary>Costos calculados para el PAX y conceptos actuales (null = sin calcular).</summary>
    [ObservableProperty]
    private ResultadoCosto? costos;

    /// <summary>Cuántas unidades producir (PAX). Por defecto 15, como en la hoja.</summary>
    [ObservableProperty]
    private string paxTexto = "15";

    /// <summary>Merma en % (ej. 10).</summary>
    [ObservableProperty]
    private string mermaTexto = "10";

    /// <summary>Mano de obra fija por unidad (ej. 42.35).</summary>
    [ObservableProperty]
    private string manoObraTexto = "0";

    /// <summary>Ganancia en % (ej. 80).</summary>
    [ObservableProperty]
    private string gananciaTexto = "80";

    /// <summary>Texto del error si el cálculo de costos falla (vacío = sin error).</summary>
    [ObservableProperty]
    private string errorCostos = string.Empty;

    // ============================================================
    // SECCIONES COLAPSABLES (paneles desplegables)
    // ============================================================

    /// <summary>Sección de fuentes abierta/cerrada (encima de ingredientes).</summary>
    [ObservableProperty]
    private bool seccionFuentesAbierta = true;

    /// <summary>Sección de ingredientes abierta/cerrada.</summary>
    [ObservableProperty]
    private bool seccionIngredientesAbierta = true;

    /// <summary>Sección de fórmula abierta/cerrada.</summary>
    [ObservableProperty]
    private bool seccionFormulaAbierta = true;

    /// <summary>Sección de pasos abierta/cerrada.</summary
    [ObservableProperty]
    private bool seccionPasosAbierta = true;

    /// <summary>Sección de costos abierta/cerrada.</summary>
    [ObservableProperty]
    private bool seccionCostosAbierta;

    /// <summary>Tap en el encabezado de fuentes: abre/cierra.</summary>
    [RelayCommand]
    private void AlternarSeccionFuentes() => SeccionFuentesAbierta = !SeccionFuentesAbierta;

    /// <summary>Tap en el encabezado de ingredientes: abre/cierra.</summary>
    [RelayCommand]
    private void AlternarSeccionIngredientes() => SeccionIngredientesAbierta = !SeccionIngredientesAbierta;

    /// <summary>Tap en el encabezado de fórmula: abre/cierra.</summary>
    [RelayCommand]
    private void AlternarSeccionFormula() => SeccionFormulaAbierta = !SeccionFormulaAbierta;

    /// <summary>Tap en el encabezado de pasos: abre/cierra.</summary>
    [RelayCommand]
    private void AlternarSeccionPasos() => SeccionPasosAbierta = !SeccionPasosAbierta;

    /// <summary>Tap en el encabezado de costos: abre/cierra.</summary>
    [RelayCommand]
    private void AlternarSeccionCostos() => SeccionCostosAbierta = !SeccionCostosAbierta;

    /// <summary>Botón "Calcular costos": arma los conceptos y llama a la calculadora.</summary>
    [RelayCommand]
    private void CalcularCostos()
    {
        ErrorCostos = string.Empty;

        // Parseos tolerantes: coma o punto decimal.
        if (!TryParseDecimal(PaxTexto, out int pax) || pax <= 0)
        {
            ErrorCostos = "El PAX debe ser un número entero mayor que cero.";
            return;
        }
        if (!TryParseDecimal(MermaTexto, out decimal merma))
        {
            ErrorCostos = "La merma debe ser un número (ej. 10 para 10%).";
            return;
        }
        if (!TryParseDecimal(ManoObraTexto, out decimal manoObra))
        {
            ErrorCostos = "La mano de obra debe ser un número (valor fijo por unidad).";
            return;
        }
        if (!TryParseDecimal(GananciaTexto, out decimal ganancia))
        {
            ErrorCostos = "La ganancia debe ser un número (ej. 80 para 80%).";
            return;
        }

        // La primera fuente con ingredientes es la "receta a calcular" (como en la hoja).
        Fuente? fuente = Fuentes.FirstOrDefault(f => f.Ingredientes != null && f.Ingredientes.Any());
        if (fuente == null)
        {
            ErrorCostos = "La receta no tiene ingredientes todavía.";
            return;
        }

        try
        {
            List<ConceptoCosto> conceptos =
            [
                new ConceptoCosto { Concepto = "Merma", Cantidad = merma, EsPorcentaje = true },
                new ConceptoCosto { Concepto = "Mano de obra", Cantidad = manoObra, EsPorcentaje = false },
                new ConceptoCosto { Concepto = "Ganancia", Cantidad = ganancia, EsPorcentaje = true },
            ];

            Costos = Calculadora.Calcular(Receta!, fuente, pax, conceptos);
        }
        catch (Exception ex)
        {
            // Cualquier error de cálculo (conversión inexistente, presentación en
            // 0, datos incompletos...) se muestra en pantalla — NUNCA debe tumbar
            // la app. Si aparece un bug de verdad, se verá aquí su mensaje.
            ErrorCostos = ex.Message;
        }
    }

    /// <summary>Doble TryParse (cultura actual + invariante) para enteros y decimales.</summary>
    private static bool TryParseDecimal<T>(string texto, out T valor) where T : struct, IParsable<T>
    {
        valor = default;
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        bool ok = T.TryParse(texto.Trim(), CultureInfo.CurrentCulture, out T resultado);
        if (ok)
        {
            valor = resultado;
            return true;
        }

        // Segundo intento con cultura invariante (punto decimal).
        return T.TryParse(texto.Trim(), CultureInfo.InvariantCulture, out valor);
    }

    public DetalleRecetaViewModel(ServicioRecetas servicioRecetas, ServicioFormulas servicioFormulas, RecetarioDbContextOptionsFactory fabricaDb)
    {
        this.servicioRecetas = servicioRecetas;
        this.servicioFormulas = servicioFormulas;
        this.fabricaDb = fabricaDb;
    }

    /// <summary>Cuando llega el Id por navegación, carga la receta.</summary>
    partial void OnRecetaIdChanged(int value)
    {
        CargarRecetaCommand.Execute(null);
    }

    // ============================================================
    // COMANDOS
    // ============================================================

    /// <summary>
    /// Carga la receta completa desde la BD y llena las propiedades de la pantalla.
    /// </summary>
    [RelayCommand]
    private async Task CargarRecetaAsync()
    {
        await EjecutarSeguroAsync(CargarRecetaSeguroAsync);
    }

    private async Task CargarRecetaSeguroAsync()
    {
        // TODO(Jeison): implementar.
        // 1. var receta = servicioRecetas.ObtenerPorId(RecetaId);
        Receta? receta = servicioRecetas.ObtenerPorId(RecetaId);
        // 2. Si es null → volver atrás: await Shell.Current.GoToAsync("..");
        if (receta == null)
        {
            await Shell.Current.GoToAsync("..");
            return;
        }
        // 3. Si no: Receta = receta; y llenar Titulo, Descripcion, PesoProducto,
        Receta = receta;
        Titulo = $"{receta.Nombre} ({receta.Categoria?.Nombre})";
        Descripcion = receta.Descripcion ?? string.Empty;
        PesoProducto = $"{receta.PesoProducto} g por unidad";

        //    Fuentes y Procesos con los datos de la receta.
        //    Titulo sugerido: $"{receta.Nombre} ({receta.Categoria?.Nombre})"
        //    PesoProducto: $"{receta.PesoProducto} g por unidad"
        Fuentes = receta.Fuentes;
        Procesos = receta.Procesos.OrderBy(p => p.Orden).ToList();
        PesoProducto = $"{receta.PesoProducto} g por unidad";

        // Selector de fuentes: todas seleccionadas por defecto.
        FuentesSeleccion = receta.Fuentes
            .Select(f => new FuenteSeleccionVista { Nombre = f.Nombre, Incluida = true, Fuente = f })
            .ToList();
        OnPropertyChanged(nameof(MostrarSelectorFuentes));

        RefrescarTablas();
    }

    /// <summary>
    /// Calcula la fórmula de cada fuente con la vista activa del toggle.
    /// Si algo falla (ej. un ingrediente sin cantidad/unidad, o una
    /// presentación del catálogo en 0), la fuente se omite y se avisa en
    /// pantalla — NUNCA tumba la pantalla.
    /// </summary>
    private void CalcularFormulas()
    {
        List<FormulaFuenteVista> resultado = new List<FormulaFuenteVista>();
        List<string> avisos = new List<string>();

        foreach (Fuente fuente in FuentesSeleccion.Where(s => s.Incluida && s.Fuente != null).Select(s => s.Fuente!))
        {
            try
            {
                List<RenglonFormula> renglones = IndiceVistaSeleccionada == 0
                    ? servicioFormulas.CalcularVistaPanadero(fuente)
                    : servicioFormulas.CalcularVistaPastelero(fuente);

                resultado.Add(new FormulaFuenteVista
                {
                    NombreFuente = fuente.Nombre,
                    Renglones = renglones
                });
            }
            catch (Exception ex)
            {
                // Fuente problemática (datos incompletos, conversión inexistente,
                // presentación en 0...): se omite y se avisa. Antes solo se
                // atrapaba ArgumentException y las demás excepciones se escapaban
                // → crash al seleccionar fuente en el picker.
                avisos.Add($"{fuente.Nombre}: {ex.Message}");
                Debug.WriteLine($"Fórmula omitida para '{fuente.Nombre}': {ex.Message}");
            }
        }

        Formulas = resultado;
        AvisoFormulas = avisos.Count > 0
            ? "⚠️ Algunas fuentes no se pudieron calcular (revisa cantidad/unidad de sus ingredientes):\n" + string.Join("\n", avisos)
            : string.Empty;
    }

    /// <summary>
    /// Regenera las tablas (ingredientes y fórmula) con las fuentes visibles
    /// según el modo (una con picker, o las marcadas con VS).
    /// </summary>
    private void RefrescarTablas()
    {
        List<Fuente> visibles = FuentesVisibles();

        // Tabla de ingredientes: Ingrediente | Peso | Unidad (1 fuente) o
        // Ingrediente | Fuente1 | Fuente2 (VS).
        TablaIngredientes = ConstruirTablaIngredientes(visibles);

        // Tabla de fórmula: Ingrediente | Peso | % (1 fuente) o
        // Ingrediente | F1: peso (%) | F2: peso (%) (VS).
        TablaFormula = ConstruirTablaFormula(visibles);
    }

    /// <summary>
    /// Tabla de ingredientes: con 1 fuente, columnas Ingrediente | Cantidad |
    /// Unidad; en modo VS, Ingrediente | Fuente1 | Fuente2... (celda vacía si
    /// la fuente no usa ese ingrediente).
    /// </summary>
    private List<FilaComparativaVista> ConstruirTablaIngredientes(List<Fuente> fuentes)
    {
        if (fuentes.Count == 0)
        {
            return [];
        }

        // Encabezado.
        List<FilaComparativaVista> tabla =
        [
            new FilaComparativaVista
            {
                EsEncabezado = true,
                PrimeraColumna = "Ingrediente",
                Valores = fuentes.Count == 1
                    ? ["Cantidad", "Unidad"]
                    : fuentes.Select(f => f.Nombre).ToList()
            }
        ];

        // Con 1 fuente: una fila por ingrediente con cantidad y unidad.
        if (fuentes.Count == 1)
        {
            foreach (RecetaIngrediente ri in fuentes[0].Ingredientes ?? [])
            {
                tabla.Add(new FilaComparativaVista
                {
                    EsEncabezado = false,
                    PrimeraColumna = ri.Ingrediente?.Nombre ?? "(sin nombre)",
                    Valores = [ri.Cantidad.ToString(), ri.Unidad?.Nombre ?? ""]
                });
            }
            return tabla;
        }

        // Modo VS: unión de ingredientes, valor por fuente (vacío si no está).
        List<string> nombres = [];
        foreach (Fuente fuente in fuentes)
        {
            foreach (RecetaIngrediente ri in fuente.Ingredientes ?? [])
            {
                string nombre = ri.Ingrediente?.Nombre ?? "(sin nombre)";
                if (!nombres.Contains(nombre))
                {
                    nombres.Add(nombre);
                }
            }
        }

        foreach (string nombre in nombres)
        {
            List<string> valores = new List<string>();
            foreach (Fuente fuente in fuentes)
            {
                RecetaIngrediente? ri = (fuente.Ingredientes ?? [])
                    .FirstOrDefault(x => (x.Ingrediente?.Nombre ?? "(sin nombre)") == nombre);
                valores.Add(ri == null
                    ? string.Empty
                    : $"{ri.Cantidad} {ri.Unidad?.Nombre}");
            }

            tabla.Add(new FilaComparativaVista
            {
                EsEncabezado = false,
                PrimeraColumna = nombre,
                Valores = valores
            });
        }

        return tabla;
    }

    /// <summary>
    /// Tabla de fórmula: con 1 fuente, columnas Ingrediente | Peso (g) | %;
    /// en modo VS, Ingrediente | F1: peso (%) | F2: peso (%)...
    /// Usa la vista activa (panadero/pastelero) del toggle.
    /// </summary>
    private List<FilaComparativaVista> ConstruirTablaFormula(List<Fuente> fuentes)
    {
        if (fuentes.Count == 0)
        {
            return [];
        }

        // Calcula la fórmula de cada fuente visible (omitiendo las que fallan).
        List<(string Nombre, List<RenglonFormula> Renglones)> formulas = new List<(string, List<RenglonFormula>)>();
        List<string> avisos = new List<string>();
        foreach (Fuente fuente in fuentes)
        {
            try
            {
                List<RenglonFormula> renglones = IndiceVistaSeleccionada == 0
                    ? servicioFormulas.CalcularVistaPanadero(fuente)
                    : servicioFormulas.CalcularVistaPastelero(fuente);
                formulas.Add((fuente.Nombre, renglones));
            }
            catch (Exception ex)
            {
                // Cualquier error (datos incompletos, conversión inexistente,
                // presentación en 0...) omite la fuente y avisa — no crashea.
                avisos.Add($"{fuente.Nombre}: {ex.Message}");
                Debug.WriteLine($"Fórmula omitida para '{fuente.Nombre}': {ex.Message}");
            }
        }

        AvisoFormulas = avisos.Count > 0
            ? "⚠️ Algunas fuentes no se pudieron calcular (revisa cantidad/unidad de sus ingredientes):\n" + string.Join("\n", avisos)
            : string.Empty;

        if (formulas.Count == 0)
        {
            return [];
        }

        // Encabezado.
        List<FilaComparativaVista> tabla =
        [
            new FilaComparativaVista
            {
                EsEncabezado = true,
                PrimeraColumna = "Ingrediente",
                Valores = formulas.Count == 1
                    ? ["Peso (g)", "%"]
                    : formulas.Select(f => f.Nombre).ToList()
            }
        ];

        // Con 1 fuente: Ingrediente | Peso | %.
        if (formulas.Count == 1)
        {
            foreach (RenglonFormula renglon in formulas[0].Renglones)
            {
                tabla.Add(new FilaComparativaVista
                {
                    EsEncabezado = false,
                    PrimeraColumna = renglon.NombreIngrediente,
                    Valores = [renglon.Gramos.ToString(), $"{renglon.Porcentaje} %"]
                });
            }
            return tabla;
        }

        // Modo VS: unión de ingredientes, "peso (%)" por fuente.
        List<string> nombres = formulas
            .SelectMany(f => f.Renglones)
            .Select(r => r.NombreIngrediente)
            .Distinct()
            .ToList();

        foreach (string nombre in nombres)
        {
            List<string> valores = new List<string>();
            foreach ((string nombreFuente, List<RenglonFormula> renglones) in formulas)
            {
                RenglonFormula? renglon = renglones.FirstOrDefault(r => r.NombreIngrediente == nombre);
                valores.Add(renglon == null
                    ? string.Empty
                    : $"{renglon.Gramos} g ({renglon.Porcentaje} %)");
            }

            tabla.Add(new FilaComparativaVista
            {
                EsEncabezado = false,
                PrimeraColumna = nombre,
                Valores = valores
            });
        }

        return tabla;
    }
    /// <summary>
    /// Botón "Editar": navega a la pantalla de edición con el Id actual.
    /// </summary>
    [RelayCommand]
    private async Task EditarRecetaAsync()
    {
        // TODO(Jeison): implementar.
        //   await Shell.Current.GoToAsync($"recetas/editar?id={RecetaId}");
        await Shell.Current.GoToAsync($"recetas/editar?id={RecetaId}");

    }

    /// <summary>
    /// Botón "Editar contenido": abre el wizard de receta (secciones
    /// desplegables) con esta receta cargada.
    /// </summary>
    [RelayCommand]
    private async Task EditarContenidoAsync()
    {
        await Shell.Current.GoToAsync($"recetas/editar?id={RecetaId}");
    }

    /// <summary>
    /// Botón "Eliminar": pide confirmación y, si acepta, borra y vuelve a la lista.
    /// </summary>
    [RelayCommand]
    private async Task EliminarRecetaAsync()
    {
        await EjecutarSeguroAsync(EliminarRecetaSeguroAsync);
    }
    private async Task EliminarRecetaSeguroAsync()
    {
        // TODO(Jeison): implementar.
        // 1. Confirmar con el usuario:
        //      bool confirma = await Shell.Current.DisplayAlert(
        //          "Eliminar receta", "¿Seguro que quieres eliminarla? No se puede deshacer.",
        //          "Sí, eliminar", "Cancelar");
        bool confirma = await Shell.Current.DisplayAlertAsync(
            "Eliminar receta", "¿Seguro que quieres eliminarla? No se puede deshacer.",
            "Sí, eliminar", "Cancelar");
        // 2. Si confirma: var resultado = servicioRecetas.Eliminar(RecetaId);
        if (confirma)
        {
            var resultado = servicioRecetas.Eliminar(RecetaId);
            // 3. Si resultado.Exito → await Shell.Current.GoToAsync("..");
            if (resultado.Exito)
            {
                await Shell.Current.GoToAsync("..");
            }
            else
            {
                //    Si no → mostrar resultado.Errores con DisplayAlert.
                await Shell.Current.DisplayAlertAsync("Error", string.Join("\n", resultado.Errores), "OK");
            }
        }
    }
}

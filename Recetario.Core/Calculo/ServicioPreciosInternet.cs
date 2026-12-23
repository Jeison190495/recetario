using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Recetario.Core.Calculo;

/// <summary>
/// Una referencia de precio devuelta por la búsqueda en internet:
/// de qué tienda, a cuánto, y en qué presentación (ej. "D1, $2.500, 500 g").
/// </summary>
public class ReferenciaPrecioInternet
{
    /// <summary>Nombre de la tienda (ej. "D1", "Éxito", "Carulla").</summary>
    public string Tienda { get; set; } = string.Empty;

    /// <summary>Precio del producto en la tienda (COP).</summary>
    public decimal Valor { get; set; }

    /// <summary>Cantidad que trae la presentación (ej. 500).</summary>
    public decimal Cantidad { get; set; }

    /// <summary>Unidad de la presentación (ej. "g", "kg", "ml", "lt", "und").</summary>
    public string Unidad { get; set; } = string.Empty;

    /// <summary>Nombre del producto visto en la tienda (ej. "Harina panificable D1 500g").</summary>
    public string? Producto { get; set; }
}

/// <summary>
/// Resultado de la búsqueda para UN ingrediente: referencias + promedio
/// convertido a la presentación que usa el ingrediente en la app.
/// </summary>
public class ResultadoPrecioIngrediente
{
    public int IngredienteId { get; set; }

    /// <summary>Nombre del ingrediente consultado.</summary>
    public string NombreIngrediente { get; set; } = string.Empty;

    /// <summary>Referencias encontradas (0 si la búsqueda falló para este ingrediente).</summary>
    public List<ReferenciaPrecioInternet> Referencias { get; set; } = [];

    /// <summary>Promedio convertido a la presentación del ingrediente (lo que se escribiría en ValorPresentacion).</summary>
    public decimal? PromedioConvertido { get; set; }

    /// <summary>Error si la búsqueda falló para este ingrediente (no tumba el flujo).</summary>
    public string? Error { get; set; }
}

/// <summary>
/// Busca precios de mercado de ingredientes usando un proveedor de IA con
/// búsqueda web (configurado por el usuario en Ajustes: proveedor + API key).
/// El servicio NO escribe nada en la BD: solo consulta y devuelve resultados
/// para que el usuario apruebe (o rechace) desde la pantalla de ingredientes.
/// </summary>
public class ServicioPreciosInternet
{
    private static readonly HttpClient http = new()
    {
        Timeout = TimeSpan.FromSeconds(60)
    };

    private readonly string proveedor;
    private readonly string apiKey;
    private readonly string modelo;
    private readonly string ciudad;

    public ServicioPreciosInternet(string proveedor, string apiKey, string modelo, string ciudad)
    {
        this.proveedor = proveedor;
        this.apiKey = apiKey ?? string.Empty;
        this.modelo = string.IsNullOrWhiteSpace(modelo) ? null! : modelo;
        this.ciudad = string.IsNullOrWhiteSpace(ciudad) ? "Colombia" : ciudad.Trim();
    }

    /// <summary>
    /// Busca precios para un ingrediente. Devuelve el resultado con referencias
    /// (3-5) y el promedio convertido a la presentación del ingrediente, o un
    /// Error explicativo si no se pudo (sin lanzar excepción).
    /// </summary>
    public async Task<ResultadoPrecioIngrediente> BuscarPrecioAsync(
        int ingredienteId, string nombreIngrediente,
        decimal cantidadPresentacion, string unidadPresentacion)
    {
        ResultadoPrecioIngrediente resultado = new()
        {
            IngredienteId = ingredienteId,
            NombreIngrediente = nombreIngrediente
        };

        try
        {
            string respuestaJson = await ConsultarProveedorAsync(nombreIngrediente, unidadPresentacion);
            List<ReferenciaPrecioInternet> referencias = ParsearReferencias(respuestaJson);

            if (referencias.Count == 0)
            {
                resultado.Error = "La búsqueda no devolvió referencias para este ingrediente.";
                return resultado;
            }

            resultado.Referencias = referencias;
            resultado.PromedioConvertido = CalcularPromedioConvertido(referencias, cantidadPresentacion, unidadPresentacion);
        }
        catch (Exception ex)
        {
            // Nunca tumba el flujo: el error viaja en el resultado.
            resultado.Error = ex.Message;
        }

        return resultado;
    }

    /// <summary>
    /// Promedio de las referencias convertido a la presentación del ingrediente.
    /// Ej.: referencias en kg → precio por gramo × CantidadPresentacion del ingrediente.
    /// </summary>
    public static decimal? CalcularPromedioConvertido(
        List<ReferenciaPrecioInternet> referencias, decimal cantidadPresentacion, string unidadPresentacion)
    {
        if (referencias == null || referencias.Count == 0 || cantidadPresentacion <= 0)
            return null;

        List<decimal> preciosPorPresentacion = [];
        foreach (ReferenciaPrecioInternet referencia in referencias)
        {
            if (referencia.Valor <= 0 || referencia.Cantidad <= 0)
                continue;

            // Precio por unidad de la referencia (ej. $/g si la referencia es en gramos)
            decimal precioPorUnidad = referencia.Valor / referencia.Cantidad;

            // ¿La referencia y el ingrediente usan la misma unidad?
            if (MismaUnidad(referencia.Unidad, unidadPresentacion))
            {
                preciosPorPresentacion.Add(precioPorUnidad * cantidadPresentacion);
            }
            else
            {
                // Conversión de unidades (kg→g, lt→ml, etc.) con factores fijos.
                // FactorConversion devuelve "cuántas unidades destino hay en una
                // unidad origen" (kg→g = 1000). El precio por unidad destino es
                // el precio por unidad origen DIVIDIDO por ese factor:
                // $6.000/kg ÷ 1000 g/kg = $6/g.
                decimal? factor = FactorConversion(referencia.Unidad, unidadPresentacion);
                if (factor == null || factor.Value == 0)
                    continue; // unidad no convertible: se descarta la referencia

                preciosPorPresentacion.Add(precioPorUnidad / factor.Value * cantidadPresentacion);
            }
        }

        if (preciosPorPresentacion.Count == 0)
            return null;

        return Math.Round(preciosPorPresentacion.Average(), 2);
    }

    /// <summary>Wrapper de instancia para usar desde BuscarPrecioAsync.</summary>
    private decimal? PromedioConvertido(List<ReferenciaPrecioInternet> referencias, decimal cantidad, string unidad)
        => CalcularPromedioConvertido(referencias, cantidad, unidad);

    /// <summary>
    /// Llama al proveedor de IA (chat completions con búsqueda web) y devuelve
    /// el texto JSON con las referencias. Lanza excepción si falla (la captura
    /// BuscarPrecioAsync y la convierte en Error del resultado).
    /// </summary>
    private async Task<string> ConsultarProveedorAsync(string nombreIngrediente, string unidadPresentacion)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("No hay API key configurada. Configúrala en Ajustes.");

        string prompt =
            "Busca en internet precios actuales en " + ciudad + " (Colombia) del producto: \"" + nombreIngrediente + "\". " +
            "Devuelve entre 3 y 5 referencias de tiendas diferentes (ej. D1, Ara, Éxito, Carulla, Makro). " +
            "Responde SOLO con un JSON válido, sin explicaciones, con esta forma exacta: " +
            "[{\"tienda\":\"D1\",\"valor\":2500,\"cantidad\":500,\"unidad\":\"g\",\"producto\":\"Harina D1 500g\"}]. " +
            "cantidad es el tamaño de la presentación y unidad su unidad (g, kg, ml, lt o und). " +
            "Si no encuentras el producto exacto, usa el equivalente más cercano del mismo tipo.";

        StringContent contenido;

        switch (proveedor)
        {
            case "Globant GEAI":
                // GEAI usa un gateway compatible con OpenAI; el endpoint se pasa
                // por variable de entorno del dispositivo (avanzado, opcional).
                string baseUrl = Environment.GetEnvironmentVariable("GEAI_BASE_URL") ?? "https://api.geai.globant.com/v1";
                contenido = CrearCuerpoOpenAI(prompt);
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                HttpResponseMessage respuestaGeai = await http.PostAsync(baseUrl.TrimEnd('/') + "/chat/completions", contenido);
                respuestaGeai.EnsureSuccessStatusCode();
                return await ExtraerTextoRespuesta(respuestaGeai);

            case "OpenAI":
                contenido = CrearCuerpoOpenAI(prompt);
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                HttpResponseMessage respuestaOpenai = await http.PostAsync("https://api.openai.com/v1/chat/completions", contenido);
                respuestaOpenai.EnsureSuccessStatusCode();
                return await ExtraerTextoRespuesta(respuestaOpenai);

            case "Anthropic":
                contenido = CrearCuerpoAnthropic(prompt);
                using (HttpRequestMessage peticion = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages"))
                {
                    peticion.Headers.Add("x-api-key", apiKey);
                    peticion.Headers.Add("anthropic-version", "2023-06-01");
                    peticion.Content = contenido;
                    HttpResponseMessage respuestaAnthropic = await http.SendAsync(peticion);
                    respuestaAnthropic.EnsureSuccessStatusCode();
                    return await ExtraerTextoRespuesta(respuestaAnthropic);
                }

            case "Google Gemini":
                string urlGemini = "https://generativelanguage.googleapis.com/v1beta/models/" +
                    (string.IsNullOrWhiteSpace(modelo) ? "gemini-2.0-flash" : modelo.Trim()) +
                    ":generateContent?key=" + Uri.EscapeDataString(apiKey);
                contenido = CrearCuerpoGemini(prompt);
                HttpResponseMessage respuestaGemini = await http.PostAsync(urlGemini, contenido);
                respuestaGemini.EnsureSuccessStatusCode();
                return await ExtraerTextoRespuesta(respuestaGemini);

            default:
                throw new InvalidOperationException("Proveedor no soportado: " + proveedor);
        }
    }

    /// <summary>Cuerpo estándar OpenAI-compatible (OpenAI y GEAI).</summary>
    private StringContent CrearCuerpoOpenAI(string prompt)
    {
        object cuerpo = new
        {
            model = string.IsNullOrWhiteSpace(modelo) ? "gpt-4o-mini-search-preview" : modelo.Trim(),
            messages = new[]
            {
                new { role = "user", content = prompt }
            }
        };
        return new StringContent(JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json");
    }

    /// <summary>Cuerpo de Anthropic (messages API).</summary>
    private StringContent CrearCuerpoAnthropic(string prompt)
    {
        object cuerpo = new
        {
            model = string.IsNullOrWhiteSpace(modelo) ? "claude-3-5-haiku-latest" : modelo.Trim(),
            max_tokens = 1024,
            messages = new[]
            {
                new { role = "user", content = prompt }
            }
        };
        return new StringContent(JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json");
    }

    /// <summary>Cuerpo de Google Gemini.</summary>
    private static StringContent CrearCuerpoGemini(string prompt)
    {
        object cuerpo = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            }
        };
        return new StringContent(JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json");
    }

    /// <summary>Extrae el texto de la respuesta (formato OpenAI/Anthropic: choices[0].message.content).</summary>
    private static async Task<string> ExtraerTextoRespuesta(HttpResponseMessage respuesta)
    {
        using JsonDocument doc = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;
    }

    /// <summary>Extrae el texto de la respuesta de Gemini (candidates[0].content.parts[0].text).</summary>
    private static async Task<string> ExtraerTextoRespuestaGemini(HttpResponseMessage respuesta)
    {
        using JsonDocument doc = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        return doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString() ?? string.Empty;
    }

    /// <summary>
    /// Parsea el JSON de referencias que devuelve el modelo. Tolerante: si el
    /// modelo envuelve el JSON en texto o ```json, lo extrae igual.
    /// </summary>
    public static List<ReferenciaPrecioInternet> ParsearReferencias(string textoRespuesta)
    {
        List<ReferenciaPrecioInternet> referencias = [];

        if (string.IsNullOrWhiteSpace(textoRespuesta))
            return referencias;

        // Quitar envoltorios comunes: ```json ... ``` o texto antes/después del array.
        string json = textoRespuesta.Trim();
        int inicio = json.IndexOf('[');
        int fin = json.LastIndexOf(']');
        if (inicio < 0 || fin <= inicio)
            return referencias;

        json = json.Substring(inicio, fin - inicio + 1);

        try
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            foreach (JsonElement elemento in doc.RootElement.EnumerateArray())
            {
                ReferenciaPrecioInternet referencia = new()
                {
                    Tienda = elemento.TryGetProperty("tienda", out JsonElement tienda) ? tienda.GetString() ?? "" : "",
                    Valor = elemento.TryGetProperty("valor", out JsonElement valor) && valor.TryGetDecimal(out decimal v) ? valor.GetDecimal() : 0,
                    Cantidad = elemento.TryGetProperty("cantidad", out JsonElement cantidad) && cantidad.TryGetDecimal(out decimal c) ? cantidad.GetDecimal() : 0,
                    Unidad = elemento.TryGetProperty("unidad", out JsonElement unidad) ? unidad.GetString() ?? "" : "",
                    Producto = elemento.TryGetProperty("producto", out JsonElement producto) ? producto.GetString() : null
                };

                if (!string.IsNullOrWhiteSpace(referencia.Tienda) && referencia.Valor > 0)
                    referencias.Add(referencia);
            }
        }
        catch (JsonException)
        {
            // JSON malformado: devuelve lo que se haya podido parsear (posiblemente nada).
        }

        return referencias;
    }

    /// <summary>¿Las dos unidades son la misma (ignorando mayúsculas y puntos)?</summary>
    private static bool MismaUnidad(string a, string b)
    {
        return string.Equals(NormalizarUnidad(a), NormalizarUnidad(b), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Normaliza "Kg", "KG", "kg." → "kg".</summary>
    private static string NormalizarUnidad(string unidad)
    {
        return (unidad ?? string.Empty).Trim().TrimEnd('.').ToLowerInvariant();
    }

    /// <summary>
    /// Factor para convertir "precio por unidad origen" a "precio por unidad destino".
    /// Ej.: 1 kg = 1000 g → factor de kg a g = 1000.
    /// </summary>
    private static decimal? FactorConversion(string unidadOrigen, string unidadDestino)
    {
        string origen = NormalizarUnidad(unidadOrigen);
        string destino = NormalizarUnidad(unidadDestino);

        // Peso: base gramo
        decimal gramos(string u) => u switch
        {
            "g" or "gr" or "gramo" or "gramos" => 1m,
            "kg" or "kilogramo" or "kilogramos" => 1000m,
            "lb" or "libra" or "libras" => 453.592m,
            "oz" or "onza" or "onzas" => 28.3495m,
            _ => 0m
        };

        // Volumen: base mililitro
        decimal mililitros(string u) => u switch
        {
            "ml" or "mililitro" or "mililitros" => 1m,
            "lt" or "l" or "litro" or "litros" => 1000m,
            _ => 0m
        };

        decimal pesoOrigen = gramos(origen);
        decimal pesoDestino = gramos(destino);
        if (pesoOrigen > 0 && pesoDestino > 0)
            return pesoOrigen / pesoDestino;

        decimal volOrigen = mililitros(origen);
        decimal volDestino = mililitros(destino);
        if (volOrigen > 0 && volDestino > 0)
            return volOrigen / volDestino;

        // Unidades de masa↔volumen o desconocidas: no convertibles.
        return null;
    }
}

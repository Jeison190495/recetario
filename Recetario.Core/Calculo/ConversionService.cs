using Recetario.Core;

namespace Recetario.Core.Calculo;

public class ConversionService(IEnumerable<ConversionUnidad> conversiones)
{
    // Fail-fast: si alguna conversión viene sin navegaciones llenas,
    // truena aquí y no a mitad de un cálculo.
    private readonly List<ConversionUnidad> Conversiones = Validar(conversiones);

    private static List<ConversionUnidad> Validar(IEnumerable<ConversionUnidad> conversiones)
    {
        List<ConversionUnidad> lista = conversiones.ToList();

        if (lista.Any(c => c.UnidadOrigen == null || c.UnidadDestino == null))
            throw new ArgumentException(
                "Todas las conversiones deben tener sus unidades (origen y destino) cargadas.");

        if (lista.Any(c => c.Factor <= 0))
            throw new ArgumentException(
                "Todas las conversiones deben tener factor mayor que cero.");

        return lista;
    }

    public decimal Convertir(decimal cantidad, Unidad origen, Unidad destino)
    {
        if (origen.Id == destino.Id)
            return cantidad;

        // llamar a factorEntre para buscar una conversión directa o inversa
        decimal? factor = FactorEntre(origen, destino);

        if (factor.HasValue)
            return cantidad * factor.Value;

        foreach (ConversionUnidad conversion in Conversiones)
        {
            // Caso A: la fila SALE de origen (origen → X)
            if (conversion.UnidadOrigenId == origen.Id)
            {
                Unidad intermedia = conversion.UnidadDestino!;   // X = la del otro lado (garantizado por Validar)
                decimal? factorIntermedio = FactorEntre(intermedia, destino);
                if (factorIntermedio.HasValue)
                    return cantidad * conversion.Factor * factorIntermedio.Value;
            }
            // Caso B: la fila LLEGA a origen (X → origen)
            else if (conversion.UnidadDestinoId == origen.Id)
            {
                Unidad intermedia = conversion.UnidadOrigen!;    // X = la del otro lado (garantizado por Validar)
                decimal? factorIntermedio = FactorEntre(intermedia, destino);
                if (factorIntermedio.HasValue)
                    return cantidad / conversion.Factor * factorIntermedio.Value;

            }
        }

        throw new InvalidOperationException(
    $"No existe conversión de '{origen.Nombre}' a '{destino.Nombre}'."); // provisional
    }

    /// <summary>
    /// Factor para convertir 1 unidad de A a B en UN paso.
    /// Devuelve null si no existe conversión directa ni inversa entre ellas.
    /// </summary>
    private decimal? FactorEntre(Unidad desde, Unidad hasta)
    {
        // FirstOrDefault devuelve ConversionUnidad? (null si no encuentra):
        // la variable se declara nullable y el null-check de abajo la "desactiva".
        ConversionUnidad? conversionDirecta = Conversiones.FirstOrDefault(c => c.UnidadOrigenId == desde.Id && c.UnidadDestinoId == hasta.Id);
        if (conversionDirecta != null)
            return conversionDirecta.Factor;

        ConversionUnidad? conversionInversa = Conversiones.FirstOrDefault(c => c.UnidadOrigenId == hasta.Id && c.UnidadDestinoId == desde.Id);
        if (conversionInversa != null)
            return 1 / conversionInversa.Factor;

        return null;
    }

}

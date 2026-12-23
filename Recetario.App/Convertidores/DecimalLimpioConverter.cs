using System.Globalization;

namespace Recetario.App.Convertidores;

/// <summary>
/// Formatea un decimal sin ceros innecesarios: 500.0 → "500", 276.67 → "276.67".
/// Parámetro opcional: prefijo para moneda (ej. "$" → "$2500").
/// </summary>
public class DecimalLimpioConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not decimal numero)
        {
            return string.Empty;
        }

        // "0.##" quita los ceros finales: 500.0 → "500", 276.67 → "276.67"
        string numeroFormateado = numero.ToString("0.##", culture);

        // Si el parámetro es "$", lo pega delante (precio).
        string prefijo = parameter as string ?? string.Empty;
        return $"{prefijo}{numeroFormateado}";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

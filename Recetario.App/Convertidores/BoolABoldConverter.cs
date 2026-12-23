using System.Globalization;

namespace Recetario.App.Convertidores;

/// <summary>
/// bool → FontAttributes: true = Bold (para el encabezado de la tabla
/// comparativa), false = Default (filas normales).
/// </summary>
public class BoolABoldConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is true ? FontAttributes.Bold : FontAttributes.None;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

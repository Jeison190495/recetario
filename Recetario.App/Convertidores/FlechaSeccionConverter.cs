using System.Globalization;

namespace Recetario.App.Convertidores;

/// <summary>
/// bool → flecha de sección desplegable: true = "▾" (abierta), false = "▸" (cerrada).
/// </summary>
public class FlechaSeccionConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is true ? "▾" : "▸";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

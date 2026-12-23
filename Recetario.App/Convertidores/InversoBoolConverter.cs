using System.Globalization;

namespace Recetario.App.Convertidores;

/// <summary>
/// bool → bool invertido: true = false, false = true. Para mostrar el picker
/// solo cuando el toggle VS está APAGADO.
/// </summary>
public class InversoBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is not true;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is not true;
    }
}

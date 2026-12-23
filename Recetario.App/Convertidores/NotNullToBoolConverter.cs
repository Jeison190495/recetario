using System.Globalization;

namespace Recetario.App.Convertidores;

/// <summary>
/// object → bool: true si el valor no es null (para mostrar/ocultar secciones).
/// </summary>
public class NotNullToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value != null;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

using System.Globalization;

namespace Recetario.App.Convertidores;

/// <summary>
/// Devuelve true si el string NO está vacío (para mostrar/ocultar labels
/// de mensajes con IsVisible).
/// </summary>
public class StringNotEmptyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return !string.IsNullOrWhiteSpace(value as string);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

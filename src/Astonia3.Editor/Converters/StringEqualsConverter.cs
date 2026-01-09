using System.Globalization;
using Avalonia.Data.Converters;

namespace Astonia3.Editor.Converters;

/// <summary>
/// Converter that compares a string value to a parameter and returns true if they're equal.
/// </summary>
public class StringEqualsConverter : IValueConverter
{
    public static readonly StringEqualsConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string str && parameter is string param)
        {
            return str.Equals(param, StringComparison.OrdinalIgnoreCase);
        }
        return false;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        // Not needed for one-way binding
        throw new NotImplementedException();
    }
}

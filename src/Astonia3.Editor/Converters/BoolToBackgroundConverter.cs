using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Astonia3.Editor.Converters;

/// <summary>
/// Converts a boolean to a background brush (selected vs unselected).
/// </summary>
public class BoolToBackgroundConverter : IValueConverter
{
    public static readonly BoolToBackgroundConverter Instance = new();

    private static readonly IBrush SelectedBrush = new SolidColorBrush(Color.FromRgb(0, 122, 204));
    private static readonly IBrush UnselectedBrush = new SolidColorBrush(Color.FromRgb(63, 63, 70));

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isSelected)
        {
            return isSelected ? SelectedBrush : UnselectedBrush;
        }
        return UnselectedBrush;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

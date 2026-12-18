using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace LaNieve.Avalonia.Converters;

public class NumericDifferenceToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not decimal d)
            return new SolidColorBrush(Colors.Gray);

        if (d > 0)
            return new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50));
        if (d < 0)
            return new SolidColorBrush(Color.FromRgb(0xF4, 0x43, 0x36));
        return new SolidColorBrush(Color.FromRgb(0x21, 0x96, 0xF3));
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

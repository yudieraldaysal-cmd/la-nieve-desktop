using System.Globalization;
using System.Windows.Data;

namespace LaNieve.App.Converters;

public class LowStockLabelConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? "Stock bajo" : "OK";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

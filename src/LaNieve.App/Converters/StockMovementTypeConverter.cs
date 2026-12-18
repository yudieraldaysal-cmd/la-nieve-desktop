using System.Globalization;
using System.Windows.Data;
using LaNieve.Core.Enums;

namespace LaNieve.App.Converters;

public class StockMovementTypeConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value switch
        {
            StockMovementType.Entrada => "Entrada",
            StockMovementType.Salida => "Salida",
            StockMovementType.Ajuste => "Ajuste",
            _ => value?.ToString() ?? string.Empty
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

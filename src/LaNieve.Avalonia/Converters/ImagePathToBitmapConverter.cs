using System.Globalization;
using System.IO;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using LaNieve.Core.Interfaces;
using LaNieve.Avalonia;

namespace LaNieve.Avalonia.Converters;

public class ImagePathToBitmapConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string path || string.IsNullOrWhiteSpace(path))
            return null;

        try
        {
            string? full = null;
            if (File.Exists(path))
                full = path;
            else
            {
                var images = App.Services.GetRequiredService<IImageStorageService>();
                full = images.GetFullPath(path);
            }

            if (full is null || !File.Exists(full)) return null;
            return new Bitmap(full);
        }
        catch
        {
            return null;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

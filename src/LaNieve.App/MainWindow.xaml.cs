using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace LaNieve.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        TryLoadBrandingImage();
    }

    private void TryLoadBrandingImage()
    {
        var candidates = new[]
        {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "nieve.ico"),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "nieve.ico"),
            Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "nieve.ico"))
        };

        foreach (var path in candidates)
        {
            if (!File.Exists(path)) continue;
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                LogoImage.Source = bitmap;
                Icon = bitmap;
                return;
            }
            catch
            {
                // AVIF u otro formato no soportado como .ico
            }
        }
    }
}

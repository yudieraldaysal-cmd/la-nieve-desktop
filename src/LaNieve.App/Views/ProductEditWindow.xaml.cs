using System.Windows;
using LaNieve.App.ViewModels;

namespace LaNieve.App.Views;

public partial class ProductEditWindow : Window
{
    public ProductEditWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is ProductEditViewModel vm)
            vm.CloseRequested += (_, success) =>
            {
                DialogResult = success;
                Close();
            };
    }
}

using System.Windows;
using LaNieve.App.ViewModels;

namespace LaNieve.App.Views;

public partial class LicenseWindow : Window
{
    public LicenseWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnViewModelCloseRequested(object? sender, bool success)
    {
        DialogResult = success;
        Close();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is LicenseViewModel vm)
        {
            vm.CloseRequested += OnViewModelCloseRequested;
            Loaded += (_, _) => CodeTextBox.Focus();
        }
    }
}

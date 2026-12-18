using System.Windows;
using LaNieve.App.ViewModels;

namespace LaNieve.App.Views;

public partial class CategoryEditWindow : Window
{
    public CategoryEditWindow()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is CategoryEditViewModel vm)
                vm.CloseRequested += (_, ok) => { DialogResult = ok; Close(); };
        };
    }
}

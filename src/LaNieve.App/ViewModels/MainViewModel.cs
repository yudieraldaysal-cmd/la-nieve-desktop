using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaNieve.App.Views;
using Microsoft.Extensions.DependencyInjection;

namespace LaNieve.App.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private object? _currentView;
    private string _currentSection = "Productos";

    public MainViewModel()
    {
        NavigateToProducts();
    }

    public object? CurrentView
    {
        get => _currentView;
        set => SetProperty(ref _currentView, value);
    }

    public string CurrentSection
    {
        get => _currentSection;
        set => SetProperty(ref _currentSection, value);
    }

    [RelayCommand]
    private void NavigateToProducts()
    {
        CurrentSection = "Productos";
        CurrentView = new ProductsView
        {
            DataContext = App.Services.GetRequiredService<ProductsViewModel>()
        };
    }

    [RelayCommand]
    private void NavigateToInventory()
    {
        CurrentSection = "Inventario";
        CurrentView = new InventoryView
        {
            DataContext = App.Services.GetRequiredService<InventoryViewModel>()
        };
    }

    [RelayCommand]
    private void NavigateToPos()
    {
        CurrentSection = "Ventas (POS)";
        CurrentView = new PosView
        {
            DataContext = App.Services.GetRequiredService<PosViewModel>()
        };
    }
}

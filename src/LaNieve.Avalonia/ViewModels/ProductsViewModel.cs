using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaNieve.Core.Dtos;
using LaNieve.Core.Interfaces;
using Avalonia;
using LaNieve.Avalonia.Services;
using LaNieve.Avalonia.Views;
using Microsoft.Extensions.DependencyInjection;

namespace LaNieve.Avalonia.ViewModels;

public partial class ProductsViewModel : ViewModelBase
{
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;
    private readonly IDialogService _dialogService;
    private readonly IServiceProvider _serviceProvider;

    private string _searchText = string.Empty;
    private CategoryDto? _selectedCategoryFilter;
    private ProductDto? _selectedProduct;
    private bool _categoriesLoaded;

    public ProductsViewModel(
        IProductService productService,
        ICategoryService categoryService,
        IDialogService dialogService,
        IServiceProvider serviceProvider)
    {
        _productService = productService;
        _categoryService = categoryService;
        _dialogService = dialogService;
        _serviceProvider = serviceProvider;
        _ = LoadAsync();
    }

    public ObservableCollection<ProductDto> Products { get; } = new();
    public ObservableCollection<CategoryDto> Categories { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                _ = LoadAsync();
        }
    }

    public CategoryDto? SelectedCategoryFilter
    {
        get => _selectedCategoryFilter;
        set
        {
            if (SetProperty(ref _selectedCategoryFilter, value))
                _ = LoadAsync();
        }
    }

    public ProductDto? SelectedProduct
    {
        get => _selectedProduct;
        set => SetProperty(ref _selectedProduct, value);
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(LoadCoreAsync);
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsBusy = true;
        StatusMessage = "Actualizando...";
        try { await LoadCoreAsync(); StatusMessage = null; }
        finally { IsBusy = false; }
    }

    private async Task LoadCoreAsync()
    {
        if (!_categoriesLoaded)
        {
            var categories = await _categoryService.GetAllAsync();
            Categories.Clear();
            Categories.Add(new CategoryDto { Id = 0, Name = "(Todas)" });
            foreach (var c in categories) Categories.Add(c);
            SelectedCategoryFilter ??= Categories[0];
            _categoriesLoaded = true;
        }

        var products = await _productService.GetAllAsync(
            string.IsNullOrWhiteSpace(SearchText) ? null : SearchText,
            SelectedCategoryFilter?.Id > 0 ? SelectedCategoryFilter.Id : null,
            includeInactive: true);

        Products.Clear();
        foreach (var p in products) Products.Add(p);
    }

    [RelayCommand]
    private async Task DeleteCategoryAsync()
    {
        if (SelectedCategoryFilter is null || SelectedCategoryFilter.Id == 0)
        {
            StatusMessage = "Seleccione una categoría específica en el filtro.";
            return;
        }

        var confirmed = await _dialogService.ShowConfirmAsync(
            "Confirmar eliminación",
            $"¿Eliminar categoría '{SelectedCategoryFilter.Name}'?\nSolo se eliminará si no tiene productos asociados.");

        if (!confirmed) return;

        try
        {
            IsBusy = true;
            StatusMessage = "Eliminando categoría...";
            await _categoryService.DeleteAsync(SelectedCategoryFilter.Id);
            _categoriesLoaded = false;
            await LoadCoreAsync();
            StatusMessage = "Categoría eliminada.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task NewCategoryAsync()
    {
        var vm = _serviceProvider.GetRequiredService<CategoryEditViewModel>();
        var window = new CategoryEditWindow { DataContext = vm };
        vm.CloseRequested += async (_, result) =>
        {
            window.Close(result);
            if (result)
                await LoadAsync();
        };
        _ = window.ShowDialog<bool>(GetMainWindow());
    }

    [RelayCommand]
    private async Task NewProductAsync() => await OpenEditDialogAsync(null);

    [RelayCommand]
    private async Task EditProductAsync()
    {
        if (SelectedProduct is null) return;
        await OpenEditDialogAsync(SelectedProduct);
    }

    [RelayCommand]
    private async Task DeleteProductAsync()
    {
        if (SelectedProduct is null) return;

        var confirmed = await _dialogService.ShowConfirmAsync(
            "Confirmar eliminación",
            $"¿Eliminar producto '{SelectedProduct.Name}'?\nEsta acción no se puede deshacer.");

        if (!confirmed) return;

        IsBusy = true;
        StatusMessage = "Eliminando producto...";
        try
        {
            await _productService.DeleteAsync(SelectedProduct.Id);
            await LoadCoreAsync();
            StatusMessage = "Producto eliminado.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OpenEditDialogAsync(ProductDto? product)
    {
        var vm = _serviceProvider.GetRequiredService<ProductEditViewModel>();
        vm.Initialize(product, Categories.Where(c => c.Id > 0).ToList());

        var window = new ProductEditWindow { DataContext = vm };
        vm.CloseRequested += async (_, result) =>
        {
            window.Close(result);
            if (result)
                await LoadAsync();
        };
        _ = window.ShowDialog<bool>(GetMainWindow());
    }

    private static Avalonia.Controls.Window GetMainWindow() =>
        (Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow!;
}

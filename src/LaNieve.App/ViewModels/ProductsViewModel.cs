using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaNieve.Core.Dtos;
using LaNieve.Core.Interfaces;
using LaNieve.App.Views;
using Microsoft.Extensions.DependencyInjection;

namespace LaNieve.App.ViewModels;

public partial class ProductsViewModel : ViewModelBase
{
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;

    private string _searchText = string.Empty;
    private CategoryDto? _selectedCategoryFilter;
    private ProductDto? _selectedProduct;
    private bool _categoriesLoaded;

    public ProductsViewModel(IProductService productService, ICategoryService categoryService)
    {
        _productService = productService;
        _categoryService = categoryService;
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

        var result = System.Windows.MessageBox.Show(
            $"¿Eliminar categoría '{SelectedCategoryFilter.Name}'?\nSolo se eliminará si no tiene productos asociados.",
            "Confirmar eliminación",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (result != System.Windows.MessageBoxResult.Yes) return;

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
    private void NewCategory()
    {
        var vm = App.Services.GetRequiredService<CategoryEditViewModel>();
        var window = new CategoryEditWindow
        {
            DataContext = vm,
            Owner = System.Windows.Application.Current.MainWindow
        };
        if (window.ShowDialog() == true)
            _ = LoadAsync();
    }

    [RelayCommand]
    private void NewProduct() => OpenEditDialog(null);

    [RelayCommand]
    private void EditProduct()
    {
        if (SelectedProduct is null) return;
        OpenEditDialog(SelectedProduct);
    }

    [RelayCommand]
    private async Task DeleteProductAsync()
    {
        if (SelectedProduct is null) return;

        var result = System.Windows.MessageBox.Show(
            $"¿Eliminar producto '{SelectedProduct.Name}'?\nEsta acción no se puede deshacer.",
            "Confirmar eliminación",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (result != System.Windows.MessageBoxResult.Yes) return;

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

    private void OpenEditDialog(ProductDto? product)
    {
        var vm = App.Services.GetRequiredService<ProductEditViewModel>();
        vm.Initialize(product, Categories.Where(c => c.Id > 0).ToList());

        var window = new ProductEditWindow
        {
            DataContext = vm,
            Owner = System.Windows.Application.Current.MainWindow
        };
        if (window.ShowDialog() == true)
            _ = LoadAsync();
    }
}

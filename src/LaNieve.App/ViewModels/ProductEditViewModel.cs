using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaNieve.Core.Dtos;
using LaNieve.Core.Interfaces;
using Microsoft.Win32;

namespace LaNieve.App.ViewModels;

public partial class ProductEditViewModel : ViewModelBase
{
    private readonly IProductService _productService;

    private int? _id;
    private CategoryDto? _selectedCategory;
    private string _sku = string.Empty;
    private string _name = string.Empty;
    private decimal _salePrice;
    private decimal _costPrice;
    private int _stockQuantity;
    private int _minStock = 5;
    private bool _isActive = true;
    private string? _errorMessage;
    private string? _imagePath;
    private string? _pendingImageSourcePath;

    public ProductEditViewModel(IProductService productService) =>
        _productService = productService;

    public event EventHandler<bool>? CloseRequested;

    public ObservableCollection<CategoryDto> Categories { get; } = new();

    public string WindowTitle => _id.HasValue ? "Editar producto" : "Nuevo producto";

    public CategoryDto? SelectedCategory
    {
        get => _selectedCategory;
        set => SetProperty(ref _selectedCategory, value);
    }

    public string Sku { get => _sku; set => SetProperty(ref _sku, value); }
    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public decimal SalePrice { get => _salePrice; set => SetProperty(ref _salePrice, value); }
    public decimal CostPrice { get => _costPrice; set => SetProperty(ref _costPrice, value); }
    public int StockQuantity { get => _stockQuantity; set => SetProperty(ref _stockQuantity, value); }
    public int MinStock { get => _minStock; set => SetProperty(ref _minStock, value); }
    public bool IsActive { get => _isActive; set => SetProperty(ref _isActive, value); }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public string? ImagePath
    {
        get => _imagePath;
        set => SetProperty(ref _imagePath, value);
    }

    public string? PendingImageSourcePath
    {
        get => _pendingImageSourcePath;
        private set => SetProperty(ref _pendingImageSourcePath, value);
    }

    public void Initialize(ProductDto? product, IReadOnlyList<CategoryDto> categories)
    {
        Categories.Clear();
        foreach (var c in categories) Categories.Add(c);
        PendingImageSourcePath = null;

        if (product is null)
        {
            _id = null;
            ImagePath = null;
            SelectedCategory = Categories.FirstOrDefault();
            OnPropertyChanged(nameof(WindowTitle));
            return;
        }

        _id = product.Id;
        Sku = product.Sku;
        Name = product.Name;
        SalePrice = product.SalePrice;
        CostPrice = product.CostPrice;
        StockQuantity = product.StockQuantity;
        MinStock = product.MinStock;
        IsActive = product.IsActive;
        ImagePath = product.ImagePath;
        SelectedCategory = Categories.FirstOrDefault(c => c.Id == product.CategoryId);
        OnPropertyChanged(nameof(WindowTitle));
    }

    [RelayCommand]
    private void PickImage()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Imágenes|*.jpg;*.jpeg;*.png;*.webp;*.bmp",
            Title = "Seleccionar foto del producto"
        };
        if (dialog.ShowDialog() == true)
        {
            PendingImageSourcePath = dialog.FileName;
            ImagePath = dialog.FileName;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;
        if (SelectedCategory is null)
        {
            ErrorMessage = "Seleccione una categoría.";
            return;
        }

        try
        {
            await RunAsync(async () =>
            {
                await _productService.SaveAsync(new SaveProductRequest
                {
                    Id = _id,
                    CategoryId = SelectedCategory.Id,
                    Sku = Sku,
                    Name = Name,
                    SalePrice = SalePrice,
                    CostPrice = CostPrice,
                    StockQuantity = StockQuantity,
                    MinStock = MinStock,
                    IsActive = IsActive,
                    ImagePath = ImagePath,
                    PendingImageSourcePath = PendingImageSourcePath
                });
            });
            CloseRequested?.Invoke(this, true);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);
}

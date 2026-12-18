using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaNieve.Core.Dtos;
using LaNieve.Core.Enums;
using LaNieve.Core.Interfaces;
using LaNieve.App.Controls;

namespace LaNieve.App.ViewModels;

public partial class InventoryViewModel : ViewModelBase
{
    private readonly IInventoryService _inventoryService;
    private readonly IProductService _productService;
    private readonly ISalesSummaryService _salesSummary;
    private readonly IDataManagementService _dataManagement;

    private ProductDto? _selectedProduct;
    private StockMovementType _movementType = StockMovementType.Entrada;
    private int _movementQuantity = 1;
    private string _movementNotes = string.Empty;
    private string? _errorMessage;

    private SalesComparisonDto? _comparison;
    private List<ChartDataPoint> _profitChartData = new();
    private decimal _investmentAmount;
    private decimal _totalInvested;
    private int _totalProductsInStock;

    public InventoryViewModel(
        IInventoryService inventoryService,
        IProductService productService,
        ISalesSummaryService salesSummary,
        IDataManagementService dataManagement)
    {
        _inventoryService = inventoryService;
        _productService = productService;
        _salesSummary = salesSummary;
        _dataManagement = dataManagement;
        _ = LoadAsync();
    }

    public ObservableCollection<ProductDto> StockItems { get; } = new();
    public ObservableCollection<StockMovementDto> RecentMovements { get; } = new();
    public ObservableCollection<ProductDto> ProductsForMovement { get; } = new();
    public ObservableCollection<DailySalesDto> DailySalesHistory { get; } = new();
    public ObservableCollection<TopSellingProductDto> TopSellingMonth { get; } = new();
    public ObservableCollection<TopSellingProductDto> TopSellingYear { get; } = new();
    public ObservableCollection<ProductInvestmentDto> InvestmentPlan { get; } = new();

    public Array MovementTypes => Enum.GetValues(typeof(StockMovementType));

    public ProductDto? SelectedProduct
    {
        get => _selectedProduct;
        set => SetProperty(ref _selectedProduct, value);
    }

    public StockMovementType MovementType
    {
        get => _movementType;
        set => SetProperty(ref _movementType, value);
    }

    public int MovementQuantity
    {
        get => _movementQuantity;
        set => SetProperty(ref _movementQuantity, value);
    }

    public string MovementNotes
    {
        get => _movementNotes;
        set => SetProperty(ref _movementNotes, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public SalesComparisonDto? Comparison
    {
        get => _comparison;
        set
        {
            if (SetProperty(ref _comparison, value))
            {
                OnPropertyChanged(nameof(TodayRevenue));
                OnPropertyChanged(nameof(TodayProfit));
                OnPropertyChanged(nameof(YesterdayRevenue));
                OnPropertyChanged(nameof(YesterdayProfit));
                OnPropertyChanged(nameof(RevenueDayDiff));
                OnPropertyChanged(nameof(ProfitDayDiff));
                OnPropertyChanged(nameof(MonthRevenue));
                OnPropertyChanged(nameof(MonthProfit));
                OnPropertyChanged(nameof(PrevMonthRevenue));
                OnPropertyChanged(nameof(PrevMonthProfit));
                OnPropertyChanged(nameof(RevenueMonthDiff));
                OnPropertyChanged(nameof(ProfitMonthDiff));
            }
        }
    }

    public List<ChartDataPoint> ProfitChartData
    {
        get => _profitChartData;
        set => SetProperty(ref _profitChartData, value);
    }

    public decimal TotalInvested
    {
        get => _totalInvested;
        set => SetProperty(ref _totalInvested, value);
    }

    public int TotalProductsInStock
    {
        get => _totalProductsInStock;
        set => SetProperty(ref _totalProductsInStock, value);
    }

    public decimal InvestmentAmount
    {
        get => _investmentAmount;
        set => SetProperty(ref _investmentAmount, value);
    }

    public decimal TodayRevenue => Comparison?.TodayRevenue ?? 0;
    public decimal TodayProfit => Comparison?.TodayProfit ?? 0;
    public decimal YesterdayRevenue => Comparison?.YesterdayRevenue ?? 0;
    public decimal YesterdayProfit => Comparison?.YesterdayProfit ?? 0;
    public decimal RevenueDayDiff => Comparison?.RevenueDayDiff ?? 0;
    public decimal ProfitDayDiff => Comparison?.ProfitDayDiff ?? 0;

    public decimal MonthRevenue => Comparison?.MonthRevenue ?? 0;
    public decimal MonthProfit => Comparison?.MonthProfit ?? 0;
    public decimal PrevMonthRevenue => Comparison?.PrevMonthRevenue ?? 0;
    public decimal PrevMonthProfit => Comparison?.PrevMonthProfit ?? 0;
    public decimal RevenueMonthDiff => Comparison?.RevenueMonthDiff ?? 0;
    public decimal ProfitMonthDiff => Comparison?.ProfitMonthDiff ?? 0;

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(LoadCoreAsync);
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsBusy = true;
        StatusMessage = "Actualizando datos...";
        try { await LoadCoreAsync(); StatusMessage = "Datos actualizados."; }
        catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private async Task LoadCoreAsync()
    {
        var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "investment_debug.log");
        try
        {
            File.AppendAllText(logPath, $"[LoadCoreAsync START] {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");

            var stock = await _inventoryService.GetStockLevelsAsync();
            StockItems.Clear();
            foreach (var item in stock) StockItems.Add(item);

            var movements = await _inventoryService.GetRecentMovementsAsync(30);
            RecentMovements.Clear();
            foreach (var m in movements) RecentMovements.Add(m);

            var products = await _productService.GetAllAsync(includeInactive: false);
            ProductsForMovement.Clear();
            foreach (var p in products) ProductsForMovement.Add(p);

            var comparison = await _salesSummary.GetComparisonAsync();
            Comparison = comparison;

            var history = await _salesSummary.GetDailyHistoryAsync(30);
            DailySalesHistory.Clear();
            foreach (var d in history) DailySalesHistory.Add(d);

            var chartSource = history
                .OrderBy(d => d.Date)
                .TakeLast(7)
                .Select(d => new ChartDataPoint
                {
                    Label = d.Date.ToString("ddd", new System.Globalization.CultureInfo("es-ES")),
                    Value = d.TotalProfit
                })
                .ToList();

            if (chartSource.Count > 0)
                ProfitChartData = chartSource;

            var now = DateTime.Now;
            var monthStart = new DateTime(now.Year, now.Month, 1);
            var yearStart = new DateTime(now.Year, 1, 1);

            var topMonth = await _salesSummary.GetTopSellingAsync(monthStart, 5);
            TopSellingMonth.Clear();
            foreach (var t in topMonth) TopSellingMonth.Add(t);

            var topYear = await _salesSummary.GetTopSellingAsync(yearStart, 5);
            TopSellingYear.Clear();
            foreach (var t in topYear) TopSellingYear.Add(t);

            File.AppendAllText(logPath, $"[LoadCoreAsync calling GetInvestmentAsync] {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
            var inv = await _inventoryService.GetInvestmentAsync();
            TotalInvested = inv.TotalInvested;
            TotalProductsInStock = inv.TotalProducts;

            if (inv.TotalInvested == 0 && inv.TotalProducts > 0)
                StatusMessage = $"Hay {inv.TotalProducts} productos, pero todos tienen costo 0. Edite los productos y asigne un costo en la seccion Productos.";
            else if (inv.TotalInvested > 0)
                StatusMessage = $"{inv.TotalProducts} productos - Total invertido: ${inv.TotalInvested:N0}";

            File.AppendAllText(logPath, $"[LoadCoreAsync END] TotalInvested={inv.TotalInvested} TotalProducts={inv.TotalProducts}\n");
        }
        catch (Exception ex)
        {
            File.AppendAllText(logPath, $"[LoadCoreAsync ERROR] {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{ex}\n");
            var crash = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
            File.AppendAllText(crash, $"[LoadCoreAsync ERROR] {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{ex}\n");
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task RegisterMovementAsync()
    {
        ErrorMessage = null;

        if (SelectedProduct is null)
        {
            ErrorMessage = "Seleccione un producto.";
            return;
        }

        if (MovementQuantity <= 0)
        {
            ErrorMessage = "La cantidad debe ser mayor a cero.";
            return;
        }

        try
        {
            IsBusy = true;
            StatusMessage = "Registrando movimiento...";
            await _inventoryService.RegisterMovementAsync(new RegisterMovementRequest
            {
                ProductId = SelectedProduct.Id,
                Type = MovementType,
                Quantity = MovementQuantity,
                Notes = string.IsNullOrWhiteSpace(MovementNotes) ? null : MovementNotes.Trim()
            });

            MovementNotes = string.Empty;
            MovementQuantity = 1;
            await LoadCoreAsync();
            StatusMessage = "Movimiento registrado.";
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CalculateInvestmentAsync()
    {
        if (InvestmentAmount <= 0)
        {
            StatusMessage = "Ingrese un monto válido para invertir.";
            return;
        }

        try
        {
            var plan = await _inventoryService.GetInvestmentPlanAsync(InvestmentAmount);
            InvestmentPlan.Clear();
            foreach (var p in plan) InvestmentPlan.Add(p);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al calcular inversión: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ResetAllDataAsync()
    {
        var result = MessageBox.Show(
            "¿Está seguro de que desea reiniciar TODOS los datos?\n\n" +
            "Se eliminarán: ventas, productos, categorías, movimientos de stock y configuraciones.\n" +
            "Esta acción no se puede deshacer.",
            "Reiniciar datos",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        result = MessageBox.Show(
            "CONFIRMACIÓN FINAL\n\n¿Está completamente seguro? Todos los datos se perderán.",
            "Reiniciar datos",
            MessageBoxButton.YesNo,
            MessageBoxImage.Exclamation);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            IsBusy = true;
            StatusMessage = "Reiniciando datos...";
            await _dataManagement.ResetAllDataAsync();
            await LoadCoreAsync();
            StatusMessage = "Todos los datos han sido reiniciados.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al reiniciar datos: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportBackupAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Exportando respaldo...";
            await _dataManagement.ExportBackupAsync();
            StatusMessage = "Respaldo exportado correctamente.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al exportar: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ImportBackupAsync()
    {
        var result = MessageBox.Show(
            "¿Importar respaldo?\n\n" +
            "Se reemplazarán TODOS los datos actuales con los del archivo de respaldo.\n" +
            "Esta acción no se puede deshacer.",
            "Importar respaldo",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            IsBusy = true;
            StatusMessage = "Importando respaldo...";
            await _dataManagement.ImportBackupAsync();
            await LoadCoreAsync();
            StatusMessage = "Respaldo importado correctamente.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al importar: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}

using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaNieve.Core.Dtos;
using LaNieve.Core.Interfaces;
using LaNieve.Avalonia.Services;

namespace LaNieve.Avalonia.ViewModels;

public partial class PosViewModel : ViewModelBase
{
    private readonly IProductService _productService;
    private readonly ISaleService _saleService;
    private readonly ISalesSummaryService _salesSummary;
    private readonly IDialogService _dialogService;
    private readonly SemaphoreSlim _operationGate = new(1, 1);

    private string _searchText = string.Empty;
    private string? _statusMessage;
    private decimal _cartTotal;
    private decimal _totalCost;
    private decimal _totalProfit;
    private decimal _dailyRevenue;
    private decimal _dailyProfit;
    private decimal _monthlyRevenue;
    private decimal _monthlyProfit;
    private string _summaryDateText = string.Empty;
    private decimal _cashAmount;
    private decimal _digitalAmount;
    private bool _isUpdatingPayment;

    public PosViewModel(
        IProductService productService,
        ISaleService saleService,
        ISalesSummaryService salesSummary,
        IDialogService dialogService)
    {
        _productService = productService;
        _saleService = saleService;
        _salesSummary = salesSummary;
        _dialogService = dialogService;
        _ = InitializeAsync();
    }

    public ObservableCollection<ClosureItem> ClosureItems { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                _ = LoadClosureAsync();
        }
    }

    public new string? StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public decimal CartTotal
    {
        get => _cartTotal;
        set => SetProperty(ref _cartTotal, value);
    }

    public decimal TotalCost
    {
        get => _totalCost;
        set => SetProperty(ref _totalCost, value);
    }

    public decimal TotalProfit
    {
        get => _totalProfit;
        set => SetProperty(ref _totalProfit, value);
    }

    public decimal DailyRevenue
    {
        get => _dailyRevenue;
        set => SetProperty(ref _dailyRevenue, value);
    }

    public decimal DailyProfit
    {
        get => _dailyProfit;
        set => SetProperty(ref _dailyProfit, value);
    }

    public decimal MonthlyRevenue
    {
        get => _monthlyRevenue;
        set => SetProperty(ref _monthlyRevenue, value);
    }

    public decimal MonthlyProfit
    {
        get => _monthlyProfit;
        set => SetProperty(ref _monthlyProfit, value);
    }

    public string SummaryDateText
    {
        get => _summaryDateText;
        set => SetProperty(ref _summaryDateText, value);
    }

    public decimal CashAmount
    {
        get => _cashAmount;
        set
        {
            if (SetProperty(ref _cashAmount, Math.Max(0, value)))
            {
                if (!_isUpdatingPayment)
                {
                    _isUpdatingPayment = true;
                    DigitalAmount = Math.Max(0, CartTotal - value);
                    _isUpdatingPayment = false;
                }
            }
        }
    }

    public decimal DigitalAmount
    {
        get => _digitalAmount;
        set
        {
            if (SetProperty(ref _digitalAmount, Math.Max(0, value)))
            {
                if (!_isUpdatingPayment)
                {
                    _isUpdatingPayment = true;
                    CashAmount = Math.Max(0, CartTotal - value);
                    _isUpdatingPayment = false;
                }
            }
        }
    }

    private async Task InitializeAsync()
    {
        try
        {
            await ExecuteExclusiveAsync(async () =>
            {
                await LoadClosureCoreAsync();
                await RefreshSummaryCoreAsync();
            });
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al inicializar: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task LoadClosureAsync() =>
        await ExecuteExclusiveAsync(LoadClosureCoreAsync);

    [RelayCommand]
    private async Task RefreshSummaryAsync() =>
        await ExecuteExclusiveAsync(RefreshSummaryCoreAsync);

    [RelayCommand]
    private async Task RegisterClosureAsync()
    {
        var soldItems = ClosureItems.Where(c => c.Sold > 0).ToList();

        if (soldItems.Count == 0)
        {
            StatusMessage = "No hay productos con ventas que registrar.";
            return;
        }

        if (CashAmount + DigitalAmount != CartTotal)
        {
            var total = CashAmount + DigitalAmount;
            var diff = CartTotal - total;
            await _dialogService.ShowErrorAsync("Error de cuadre",
                $"La suma de efectivo (${CashAmount:N0}) y digital (${DigitalAmount:N0}) " +
                $"es ${total:N0}, pero el total de ventas es ${CartTotal:N0}.\n" +
                $"Diferencia: ${diff:N0}.\n\nAjuste los montos antes de finalizar.");
            return;
        }

        try
        {
            await ExecuteExclusiveAsync(async () =>
            {
                var items = soldItems.Select(c => new CartItemDto
                {
                    ProductId = c.ProductId,
                    Name = c.ProductName,
                    Sku = string.Empty,
                    Quantity = c.Sold,
                    UnitPrice = c.SalePrice,
                    UnitCost = c.CostPrice,
                    AvailableStock = c.InitialStock - c.Sold
                }).ToList();

                var result = await _saleService.CompleteSaleAsync(items);

                await LoadClosureCoreAsync();
                await RefreshSummaryCoreAsync();

                StatusMessage =
                    $"Cierre registrado — ${result.Total:N0} en ventas | Ganancia: ${result.TotalProfit:N0}";
            });
        }
        catch (Exception ex)
        {
            var detail = ex.InnerException?.Message;
            StatusMessage = string.IsNullOrWhiteSpace(detail) ? ex.Message : $"{ex.Message} — {detail}";
        }
    }

    private async Task LoadClosureCoreAsync()
    {
        var products = await _productService.GetAllAsync(
            string.IsNullOrWhiteSpace(SearchText) ? null : SearchText,
            includeInactive: false);

        foreach (var item in ClosureItems)
            item.PropertyChanged -= ClosureItem_PropertyChanged;
        ClosureItems.Clear();

        foreach (var p in products)
        {
            var ci = new ClosureItem
            {
                ProductId = p.Id,
                ProductName = p.Name,
                SalePrice = p.SalePrice,
                CostPrice = p.CostPrice,
                InitialStock = p.StockQuantity,
                SurplusStock = p.StockQuantity
            };
            ci.PropertyChanged += ClosureItem_PropertyChanged;
            ClosureItems.Add(ci);
        }

        RecalculateTotals();
    }

    private void ClosureItem_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ClosureItem.Sold) or nameof(ClosureItem.Revenue)
            or nameof(ClosureItem.Cost) or nameof(ClosureItem.Profit))
            RecalculateTotals();
    }

    private async Task RefreshSummaryCoreAsync()
    {
        var summary = await _salesSummary.GetSummaryAsync();
        DailyRevenue = summary.DailyRevenue;
        DailyProfit = summary.DailyProfit;
        MonthlyRevenue = summary.MonthlyRevenue;
        MonthlyProfit = summary.MonthlyProfit;
        SummaryDateText = summary.Today.ToString("dddd d 'de' MMMM yyyy", new System.Globalization.CultureInfo("es-ES"));
    }

    private async Task ExecuteExclusiveAsync(Func<Task> action, string? busyMessage = null)
    {
        await _operationGate.WaitAsync();
        try
        {
            await RunAsync(action, busyMessage);
        }
        finally
        {
            _operationGate.Release();
        }
    }

    private void RecalculateTotals()
    {
        CartTotal = ClosureItems.Sum(c => c.Revenue);
        TotalCost = ClosureItems.Sum(c => c.Cost);
        TotalProfit = ClosureItems.Sum(c => c.Profit);
        _isUpdatingPayment = true;
        _cashAmount = CartTotal;
        _digitalAmount = 0;
        OnPropertyChanged(nameof(CashAmount));
        OnPropertyChanged(nameof(DigitalAmount));
        _isUpdatingPayment = false;
    }
}

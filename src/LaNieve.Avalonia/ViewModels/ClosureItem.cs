using CommunityToolkit.Mvvm.ComponentModel;

namespace LaNieve.Avalonia.ViewModels;

public partial class ClosureItem : ObservableObject
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal SalePrice { get; set; }
    public decimal CostPrice { get; set; }
    public int InitialStock { get; set; }

    [ObservableProperty]
    private int _surplusStock;

    partial void OnSurplusStockChanged(int value)
    {
        OnPropertyChanged(nameof(Sold));
        OnPropertyChanged(nameof(Revenue));
        OnPropertyChanged(nameof(Cost));
        OnPropertyChanged(nameof(Profit));
    }

    public int Sold => InitialStock - SurplusStock;
    public decimal Revenue => Sold * SalePrice;
    public decimal Cost => Sold * CostPrice;
    public decimal Profit => Revenue - Cost;
}

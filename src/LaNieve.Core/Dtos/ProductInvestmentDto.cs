namespace LaNieve.Core.Dtos;

public class ProductInvestmentDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal CostPrice { get; set; }
    public int UnitsToBuy { get; set; }
    public decimal SubtotalCost { get; set; }
}

namespace LaNieve.Core.Dtos;

public class SaleResultDto
{
    public int SaleId { get; set; }
    public string SaleNumber { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public decimal TotalProfit { get; set; }
    public DateTime CreatedAt { get; set; }
}

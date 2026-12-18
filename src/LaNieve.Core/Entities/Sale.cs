namespace LaNieve.Core.Entities;

public class Sale
{
    public int Id { get; set; }
    public string SaleNumber { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public decimal TotalCost { get; set; }
    public decimal TotalProfit { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();
}

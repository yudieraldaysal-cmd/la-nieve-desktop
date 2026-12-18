namespace LaNieve.Core.Dtos;

public class SaveProductRequest
{
    public int? Id { get; set; }
    public int CategoryId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal SalePrice { get; set; }
    public decimal CostPrice { get; set; }
    public int StockQuantity { get; set; }
    public int MinStock { get; set; }
    public bool IsActive { get; set; } = true;
    public string? ImagePath { get; set; }
    public string? PendingImageSourcePath { get; set; }
}

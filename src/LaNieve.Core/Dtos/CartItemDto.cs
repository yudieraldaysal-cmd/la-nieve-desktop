namespace LaNieve.Core.Dtos;

public class CartItemDto
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal UnitCost { get; set; }
    public int AvailableStock { get; set; }
    public decimal Subtotal => Quantity * UnitPrice;
}

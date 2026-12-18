using LaNieve.Core.Enums;

namespace LaNieve.Core.Dtos;

public class RegisterMovementRequest
{
    public int ProductId { get; set; }
    public StockMovementType Type { get; set; }
    public int Quantity { get; set; }
    public string? Notes { get; set; }
}

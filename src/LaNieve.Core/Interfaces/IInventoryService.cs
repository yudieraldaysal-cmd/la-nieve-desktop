using LaNieve.Core.Dtos;

namespace LaNieve.Core.Interfaces;

public interface IInventoryService
{
    Task<IReadOnlyList<ProductDto>> GetStockLevelsAsync(CancellationToken ct = default);
    Task RegisterMovementAsync(RegisterMovementRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<StockMovementDto>> GetRecentMovementsAsync(int count = 50, CancellationToken ct = default);
    Task<InventoryInvestmentDto> GetInvestmentAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ProductInvestmentDto>> GetInvestmentPlanAsync(decimal amount, CancellationToken ct = default);
}

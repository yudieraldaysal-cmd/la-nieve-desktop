using LaNieve.Core.Dtos;

namespace LaNieve.Core.Interfaces;

public interface ISaleService
{
    Task<SaleResultDto> CompleteSaleAsync(IReadOnlyList<CartItemDto> items, CancellationToken ct = default);
}

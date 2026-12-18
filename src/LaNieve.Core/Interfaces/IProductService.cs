using LaNieve.Core.Dtos;

namespace LaNieve.Core.Interfaces;

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> GetAllAsync(string? search = null, int? categoryId = null, bool includeInactive = true, CancellationToken ct = default);
    Task<IReadOnlyList<ProductDto>> GetForSaleAsync(string? search = null, CancellationToken ct = default);
    Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ProductDto> SaveAsync(SaveProductRequest request, CancellationToken ct = default);
    Task DeactivateAsync(int id, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

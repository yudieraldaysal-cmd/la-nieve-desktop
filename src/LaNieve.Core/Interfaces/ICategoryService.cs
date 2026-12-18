using LaNieve.Core.Dtos;

namespace LaNieve.Core.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default);
    Task<CategoryDto> CreateAsync(string name, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

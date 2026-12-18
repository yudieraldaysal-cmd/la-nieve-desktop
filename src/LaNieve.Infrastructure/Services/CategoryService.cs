using LaNieve.Core.Dtos;
using LaNieve.Core.Entities;
using LaNieve.Core.Interfaces;
using LaNieve.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LaNieve.Infrastructure.Services;

public class CategoryService : ICategoryService
{
    private readonly LaNieveDbContext _db;

    public CategoryService(LaNieveDbContext db) => _db = db;

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.Categories
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto { Id = c.Id, Name = c.Name })
            .ToListAsync(ct);
    }

    public async Task<CategoryDto> CreateAsync(string name, CancellationToken ct = default)
    {
        var trimmed = name.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            throw new InvalidOperationException("El nombre de la categoría es obligatorio.");

        var exists = await _db.Categories.AnyAsync(
            c => c.Name.ToLower() == trimmed.ToLower(), ct);
        if (exists)
            throw new InvalidOperationException($"Ya existe la categoría '{trimmed}'.");

        var category = new Category { Name = trimmed };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);
        return new CategoryDto { Id = category.Id, Name = category.Name };
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var category = await _db.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new InvalidOperationException("Categoría no encontrada.");

        if (category.Products.Count > 0)
            throw new InvalidOperationException(
                $"No se puede eliminar '{category.Name}': tiene {category.Products.Count} producto(s) asociado(s).");

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(ct);
    }
}

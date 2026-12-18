using LaNieve.Core.Dtos;
using LaNieve.Core.Entities;
using LaNieve.Core.Interfaces;
using LaNieve.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LaNieve.Infrastructure.Services;

public class ProductService : IProductService
{
    private readonly LaNieveDbContext _db;
    private readonly IImageStorageService _images;

    public ProductService(LaNieveDbContext db, IImageStorageService images)
    {
        _db = db;
        _images = images;
    }

    public async Task<IReadOnlyList<ProductDto>> GetAllAsync(string? search = null, int? categoryId = null, bool includeInactive = true, CancellationToken ct = default)
    {
        var query = BuildQuery(search, categoryId, includeInactive, forSaleOnly: false);
        var list = await query.ToListAsync(ct);
        return list.Select(ProductMapper.ToDto).ToList();
    }

    public async Task<IReadOnlyList<ProductDto>> GetForSaleAsync(string? search = null, CancellationToken ct = default)
    {
        var query = BuildQuery(search, null, includeInactive: false, forSaleOnly: true);
        var list = await query.ToListAsync(ct);
        return list.Select(ProductMapper.ToDto).ToList();
    }

    public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
        return product is null ? null : ProductMapper.ToDto(product);
    }

    public async Task<ProductDto> SaveAsync(SaveProductRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Sku))
            throw new InvalidOperationException("El SKU es obligatorio.");
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new InvalidOperationException("El nombre es obligatorio.");

        var sku = request.Sku.Trim().ToUpperInvariant();
        var skuExists = await _db.Products.AnyAsync(
            p => p.Sku == sku && p.Id != (request.Id ?? 0), ct);
        if (skuExists)
            throw new InvalidOperationException($"Ya existe un producto con SKU '{sku}'.");

        Product product;
        if (request.Id is > 0)
        {
            product = await _db.Products.FindAsync([request.Id.Value], ct)
                ?? throw new InvalidOperationException("Producto no encontrado.");
        }
        else
        {
            product = new Product();
            _db.Products.Add(product);
        }

        product.CategoryId = request.CategoryId;
        product.Sku = sku;
        product.Name = request.Name.Trim();
        product.SalePrice = request.SalePrice;
        product.CostPrice = request.CostPrice;
        product.StockQuantity = request.StockQuantity;
        product.MinStock = request.MinStock;
        product.IsActive = request.IsActive;

        if (request.ImagePath is not null)
            product.ImagePath = string.IsNullOrWhiteSpace(request.ImagePath) ? null : request.ImagePath;

        var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "investment_debug.log");
        await File.AppendAllTextAsync(logPath,
            $"[SAVE {DateTime.Now:yyyy-MM-dd HH:mm:ss}] " +
            $"Product: {request.Name} | CostPrice (request): {request.CostPrice} | " +
            $"CostPrice (entity): {product.CostPrice} | Stock: {request.StockQuantity}\n", ct);

        await _db.SaveChangesAsync(ct);

        if (!string.IsNullOrWhiteSpace(request.PendingImageSourcePath))
        {
            var saved = await _images.SaveProductImageAsync(product.Id, request.PendingImageSourcePath, ct);
            if (saved is not null)
            {
                product.ImagePath = saved;
                await _db.SaveChangesAsync(ct);
            }
        }

        await _db.Entry(product).Reference(p => p.Category).LoadAsync(ct);
        return ProductMapper.ToDto(product);
    }

    public async Task DeactivateAsync(int id, CancellationToken ct = default)
    {
        var product = await _db.Products.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Producto no encontrado.");
        product.IsActive = false;
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var product = await _db.Products
            .Include(p => p.StockMovements)
            .Include(p => p.SaleItems)
            .FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new InvalidOperationException("Producto no encontrado.");

        if (product.ImagePath is not null)
            _images.DeleteImageIfExists(product.ImagePath);

        _db.StockMovements.RemoveRange(product.StockMovements);
        _db.SaleItems.RemoveRange(product.SaleItems);
        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);
    }

    private IQueryable<Product> BuildQuery(string? search, int? categoryId, bool includeInactive, bool forSaleOnly)
    {
        var query = _db.Products.Include(p => p.Category).AsQueryable();

        if (forSaleOnly)
            query = query.Where(p => p.IsActive && p.StockQuantity > 0);
        else if (!includeInactive)
            query = query.Where(p => p.IsActive);

        if (categoryId is > 0)
            query = query.Where(p => p.CategoryId == categoryId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Sku.ToLower().Contains(term));
        }

        return query.OrderBy(p => p.Name);
    }
}

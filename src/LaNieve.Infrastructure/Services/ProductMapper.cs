using LaNieve.Core.Dtos;
using LaNieve.Core.Entities;

namespace LaNieve.Infrastructure.Services;

internal static class ProductMapper
{
    public static ProductDto ToDto(Product p) => new()
    {
        Id = p.Id,
        CategoryId = p.CategoryId,
        CategoryName = p.Category?.Name ?? string.Empty,
        Sku = p.Sku,
        Name = p.Name,
        SalePrice = p.SalePrice,
        CostPrice = p.CostPrice,
        StockQuantity = p.StockQuantity,
        MinStock = p.MinStock,
        IsActive = p.IsActive,
        ImagePath = p.ImagePath
    };
}

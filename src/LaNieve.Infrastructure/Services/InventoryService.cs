using LaNieve.Core.Dtos;
using LaNieve.Core.Entities;
using LaNieve.Core.Enums;
using LaNieve.Core.Interfaces;
using LaNieve.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LaNieve.Infrastructure.Services;

public class InventoryService : IInventoryService
{
    private readonly LaNieveDbContext _db;

    public InventoryService(LaNieveDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProductDto>> GetStockLevelsAsync(CancellationToken ct = default)
    {
        var products = await _db.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
        return products.Select(ProductMapper.ToDto).ToList();
    }

    public async Task RegisterMovementAsync(RegisterMovementRequest request, CancellationToken ct = default)
    {
        if (request.Quantity <= 0)
            throw new InvalidOperationException("La cantidad debe ser mayor a cero.");

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == request.ProductId, ct)
            ?? throw new InvalidOperationException("Producto no encontrado.");

        var delta = request.Type switch
        {
            StockMovementType.Entrada => request.Quantity,
            StockMovementType.Salida => -request.Quantity,
            StockMovementType.Ajuste => request.Quantity,
            _ => throw new InvalidOperationException("Tipo de movimiento no válido.")
        };

        var newStock = product.StockQuantity + delta;
        if (newStock < 0)
            throw new InvalidOperationException($"Stock insuficiente. Disponible: {product.StockQuantity}.");
        product.StockQuantity = newStock;

        _db.StockMovements.Add(new StockMovement
        {
            ProductId = product.Id,
            Type = request.Type,
            Quantity = request.Quantity,
            Notes = request.Notes,
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<InventoryInvestmentDto> GetInvestmentAsync(CancellationToken ct = default)
    {
        var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "investment_debug.log");
        try
        {
            var products = await _db.Products.ToListAsync(ct);

            File.AppendAllText(logPath,
                $"===== INVESTMENT DEBUG [{DateTime.Now:yyyy-MM-dd HH:mm:ss}] =====\n");

            decimal total = 0;
            foreach (var p in products)
            {
                var subtotal = p.CostPrice * p.StockQuantity;
                total += subtotal;
                File.AppendAllText(logPath,
                    $"  Product: {p.Name} | CostPrice: {p.CostPrice} | Stock: {p.StockQuantity} | Subtotal: {subtotal}\n");
            }

            File.AppendAllText(logPath,
                $"  -----------------------------------------\n" +
                $"  TotalInvested: {total}\n" +
                $"  TotalProducts: {products.Count}\n" +
                $"============================================\n");

            return new InventoryInvestmentDto
            {
                TotalInvested = total,
                TotalProducts = products.Count
            };
        }
        catch (Exception ex)
        {
            var crash = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
            File.AppendAllText(crash,
                $"[GetInvestmentAsync ERROR] {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{ex}\n");
            File.AppendAllText(logPath,
                $"[GetInvestmentAsync ERROR] {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{ex}\n");
            return new InventoryInvestmentDto { TotalInvested = 0, TotalProducts = 0 };
        }
    }

    public async Task<IReadOnlyList<ProductInvestmentDto>> GetInvestmentPlanAsync(decimal amount, CancellationToken ct = default)
    {
        if (amount <= 0)
            return Array.Empty<ProductInvestmentDto>();

        var now = DateTime.Now;
        var yearStart = new DateTime(now.Year, 1, 1);

        // Top 10 products sold this year
        var topSales = await _db.SaleItems
            .Where(si => si.Sale.CreatedAt >= yearStart)
            .GroupBy(si => si.ProductId)
            .Select(g => new { ProductId = g.Key, TotalSold = g.Sum(si => si.Quantity) })
            .OrderByDescending(x => x.TotalSold)
            .Take(10)
            .ToListAsync(ct);

        var topProductIds = topSales.Select(x => x.ProductId).ToHashSet();
        var allProducts = await _db.Products
            .Where(p => p.IsActive && p.CostPrice > 0)
            .ToListAsync(ct);

        var result = new List<ProductInvestmentDto>();

        if (topSales.Count == 0)
        {
            // No sales history: distribute evenly among all active products
            var perProduct = amount / Math.Max(1, allProducts.Count);
            foreach (var product in allProducts)
            {
                var units = (int)(perProduct / product.CostPrice);
                if (units <= 0) continue;
                result.Add(new ProductInvestmentDto
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    CostPrice = product.CostPrice,
                    UnitsToBuy = units,
                    SubtotalCost = units * product.CostPrice
                });
            }
        }
        else
        {
            // 75% for top sellers, 25% for remaining products
            var topProducts = topSales
                .Select(ts => new
                {
                    ts.TotalSold,
                    Product = allProducts.FirstOrDefault(p => p.Id == ts.ProductId)
                })
                .Where(x => x.Product is not null)
                .ToList();

            var restProducts = allProducts
                .Where(p => !topProductIds.Contains(p.Id))
                .ToList();

            var topAmount = amount * 0.75m;
            var restAmount = amount * 0.25m;

            // Distribute topAmount proportionally by units sold
            var totalSold = topProducts.Sum(x => x.TotalSold);
            if (totalSold > 0)
            {
                foreach (var tp in topProducts)
                {
                    var share = topAmount * tp.TotalSold / totalSold;
                    var units = (int)(share / tp.Product.CostPrice);
                    if (units <= 0) continue;
                    result.Add(new ProductInvestmentDto
                    {
                        ProductId = tp.Product.Id,
                        ProductName = tp.Product.Name,
                        CostPrice = tp.Product.CostPrice,
                        UnitsToBuy = units,
                        SubtotalCost = units * tp.Product.CostPrice
                    });
                }
            }

            // Distribute restAmount evenly among remaining products
            if (restProducts.Count > 0)
            {
                var perProduct = restAmount / restProducts.Count;
                foreach (var product in restProducts)
                {
                    var units = (int)(perProduct / product.CostPrice);
                    if (units <= 0) continue;
                    result.Add(new ProductInvestmentDto
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        CostPrice = product.CostPrice,
                        UnitsToBuy = units,
                        SubtotalCost = units * product.CostPrice
                    });
                }
            }
        }

        return result;
    }

    public async Task<IReadOnlyList<StockMovementDto>> GetRecentMovementsAsync(int count = 50, CancellationToken ct = default)
    {
        return await _db.StockMovements
            .Include(m => m.Product)
            .OrderByDescending(m => m.CreatedAt)
            .Take(count)
            .Select(m => new StockMovementDto
            {
                Id = m.Id,
                ProductId = m.ProductId,
                ProductName = m.Product.Name,
                Type = m.Type,
                Quantity = m.Quantity,
                Notes = m.Notes,
                CreatedAt = m.CreatedAt
            })
            .ToListAsync(ct);
    }
}

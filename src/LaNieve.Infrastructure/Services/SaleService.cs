using LaNieve.Core.Dtos;
using LaNieve.Core.Entities;
using LaNieve.Core.Enums;
using LaNieve.Core.Interfaces;
using LaNieve.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LaNieve.Infrastructure.Services;

public class SaleService : ISaleService
{
    private static readonly SemaphoreSlim SaleGate = new(1, 1);

    private readonly LaNieveDbContext _db;
    private readonly MonthRolloverService _rollover;

    public SaleService(LaNieveDbContext db, MonthRolloverService rollover)
    {
        _db = db;
        _rollover = rollover;
    }

    public async Task<SaleResultDto> CompleteSaleAsync(IReadOnlyList<CartItemDto> items, CancellationToken ct = default)
    {
        if (items.Count == 0)
            throw new InvalidOperationException("El carrito está vacío.");

        await SaleGate.WaitAsync(ct);
        try
        {
            await _rollover.EnsureCurrentMonthAsync(ct);

            var productIds = items.Select(i => i.ProductId).Distinct().ToList();
            var products = await _db.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, ct);

            foreach (var item in items)
            {
                if (!products.TryGetValue(item.ProductId, out var product))
                    throw new InvalidOperationException($"Producto no encontrado: {item.Name}");

                if (!product.IsActive)
                    throw new InvalidOperationException($"El producto '{product.Name}' no está activo.");

                if (item.Quantity > product.StockQuantity)
                    throw new InvalidOperationException(
                        $"Stock insuficiente para '{product.Name}'. Disponible: {product.StockQuantity}, solicitado: {item.Quantity}.");
            }

            await using var transaction = await _db.Database.BeginTransactionAsync(ct);

            var saleNumber = await GenerateSaleNumberAsync(ct);
            var totalRevenue = items.Sum(i => i.Subtotal);
            var totalCost = items.Sum(i => i.UnitCost * i.Quantity);
            var totalProfit = totalRevenue - totalCost;

            var sale = new Sale
            {
                SaleNumber = saleNumber,
                Total = totalRevenue,
                TotalCost = totalCost,
                TotalProfit = totalProfit,
                CreatedAt = DateTime.Now
            };
            _db.Sales.Add(sale);
            await _db.SaveChangesAsync(ct);

            foreach (var item in items)
            {
                var product = products[item.ProductId];
                product.StockQuantity -= item.Quantity;

                _db.SaleItems.Add(new SaleItem
                {
                    SaleId = sale.Id,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    UnitCost = item.UnitCost,
                    Subtotal = item.Subtotal
                });

                _db.StockMovements.Add(new StockMovement
                {
                    ProductId = product.Id,
                    Type = StockMovementType.Salida,
                    Quantity = item.Quantity,
                    Notes = $"Venta {saleNumber}",
                    CreatedAt = DateTime.Now
                });
            }

            await _db.SaveChangesAsync(ct);

            // Update ledger on the SAME context as the transaction (atomic)
            var today = DateTime.Now;
            var ledger = await _db.MonthlyLedgers
                .FirstOrDefaultAsync(l => l.Year == today.Year && l.Month == today.Month, ct);
            if (ledger is null)
            {
                ledger = new MonthlyLedger
                {
                    Year = today.Year,
                    Month = today.Month,
                    OpeningProfit = 0,
                    Revenue = 0,
                    Cost = 0,
                    Profit = 0
                };
                _db.MonthlyLedgers.Add(ledger);
            }

            ledger.Revenue += totalRevenue;
            ledger.Cost += totalCost;
            ledger.Profit = ledger.OpeningProfit + ledger.Revenue - ledger.Cost;
            await _db.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);

            return new SaleResultDto
            {
                SaleId = sale.Id,
                SaleNumber = sale.SaleNumber,
                Total = sale.Total,
                TotalProfit = totalProfit,
                CreatedAt = sale.CreatedAt
            };
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException($"Error al guardar los cambios de la venta: {GetDeepestMessage(ex)}", ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error durante la transacción de venta: {GetDeepestMessage(ex)}", ex);
        }
        finally
        {
            SaleGate.Release();
        }
    }

    private async Task<string> GenerateSaleNumberAsync(CancellationToken ct)
    {
        var today = DateTime.Now.ToString("yyyyMMdd");
        var prefix = $"V-{today}-";
        var last = await _db.Sales
            .Where(s => s.SaleNumber.StartsWith(prefix))
            .OrderByDescending(s => s.SaleNumber)
            .Select(s => s.SaleNumber)
            .FirstOrDefaultAsync(ct);

        var seq = 1;
        if (last is not null)
        {
            var parts = last.Split('-');
            if (parts.Length == 3 && int.TryParse(parts[2], out var n))
                seq = n + 1;
        }

        return $"{prefix}{seq:D4}";
    }

    private static string GetDeepestMessage(Exception ex)
    {
        var current = ex;
        while (current.InnerException is not null)
            current = current.InnerException;

        return current.Message;
    }
}

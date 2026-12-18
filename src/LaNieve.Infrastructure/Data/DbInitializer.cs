using LaNieve.Core.Entities;
using LaNieve.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace LaNieve.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(LaNieveDbContext db, MonthRolloverService rollover, CancellationToken ct = default)
    {
        await db.Database.OpenConnectionAsync(ct);
        await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", ct);
        await db.Database.MigrateAsync(ct);
        await rollover.EnsureCurrentMonthAsync(ct);

        if (await db.Categories.AnyAsync(ct))
            return;

        var helados = new Category { Name = "Helados" };
        var postres = new Category { Name = "Postres" };
        var bebidas = new Category { Name = "Bebidas" };

        db.Categories.AddRange(helados, postres, bebidas);
        await db.SaveChangesAsync(ct);

        db.Products.AddRange(
            new Product { CategoryId = helados.Id, Sku = "HEL-001", Name = "Helado vainilla 1L", SalePrice = 4500, CostPrice = 2200, StockQuantity = 30, MinStock = 10, IsActive = true },
            new Product { CategoryId = helados.Id, Sku = "HEL-002", Name = "Helado chocolate 1L", SalePrice = 4800, CostPrice = 2400, StockQuantity = 25, MinStock = 10, IsActive = true },
            new Product { CategoryId = helados.Id, Sku = "HEL-003", Name = "Helado frutilla 1L", SalePrice = 4700, CostPrice = 2350, StockQuantity = 8, MinStock = 10, IsActive = true },
            new Product { CategoryId = postres.Id, Sku = "POS-001", Name = "Brownie porción", SalePrice = 2500, CostPrice = 900, StockQuantity = 40, MinStock = 15, IsActive = true },
            new Product { CategoryId = postres.Id, Sku = "POS-002", Name = "Waffle con crema", SalePrice = 3200, CostPrice = 1200, StockQuantity = 20, MinStock = 8, IsActive = true },
            new Product { CategoryId = bebidas.Id, Sku = "BEB-001", Name = "Milkshake vainilla", SalePrice = 3800, CostPrice = 1500, StockQuantity = 15, MinStock = 5, IsActive = true },
            new Product { CategoryId = bebidas.Id, Sku = "BEB-002", Name = "Café helado", SalePrice = 2900, CostPrice = 1100, StockQuantity = 12, MinStock = 5, IsActive = true },
            new Product { CategoryId = bebidas.Id, Sku = "BEB-003", Name = "Agua mineral 500ml", SalePrice = 1200, CostPrice = 400, StockQuantity = 50, MinStock = 20, IsActive = true }
        );

        await db.SaveChangesAsync(ct);
    }
}

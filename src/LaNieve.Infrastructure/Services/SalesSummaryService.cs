using LaNieve.Core.Dtos;
using LaNieve.Core.Interfaces;
using LaNieve.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LaNieve.Infrastructure.Services;

public class SalesSummaryService : ISalesSummaryService
{
    private readonly LaNieveDbContext _db;
    private readonly MonthRolloverService _rollover;

    public SalesSummaryService(LaNieveDbContext db, MonthRolloverService rollover)
    {
        _db = db;
        _rollover = rollover;
    }

    public async Task EnsureMonthRolloverAsync(CancellationToken ct = default) =>
        await _rollover.EnsureCurrentMonthAsync(ct);

    public async Task<SalesSummaryDto> GetSummaryAsync(CancellationToken ct = default)
    {
        await _rollover.EnsureCurrentMonthAsync(ct);

        var today = DateTime.Today;
        var startOfDay = today;
        var endOfDay = today.AddDays(1);

        var dailySales = await _db.Sales
            .Where(s => s.CreatedAt >= startOfDay && s.CreatedAt < endOfDay)
            .ToListAsync(ct);

        var dailyRevenue = dailySales.Sum(s => s.Total);
        var dailyProfit = dailySales.Sum(s => s.TotalProfit);

        var ledger = await _db.MonthlyLedgers
            .FirstOrDefaultAsync(l => l.Year == today.Year && l.Month == today.Month, ct);

        var opening = ledger?.OpeningProfit ?? 0;
        var monthlyRevenue = ledger?.Revenue ?? 0;
        var monthlyProfit = ledger?.Profit ?? opening;

        return new SalesSummaryDto
        {
            Today = today,
            DailyRevenue = dailyRevenue,
            DailyProfit = dailyProfit,
            MonthlyRevenue = monthlyRevenue,
            MonthlyProfit = monthlyProfit,
            MonthlyOpeningProfit = opening
        };
    }

    public async Task<IReadOnlyList<DailySalesDto>> GetDailyHistoryAsync(int days = 30, CancellationToken ct = default)
    {
        var from = DateTime.Today.AddDays(-(days - 1));

        var salesData = await _db.Sales
            .Where(s => s.CreatedAt >= from)
            .Include(s => s.Items)
            .ToListAsync(ct);

        return salesData
            .GroupBy(s => s.CreatedAt.Date)
            .Select(g => new DailySalesDto
            {
                Date = g.Key,
                TotalRevenue = g.Sum(s => s.Total),
                TotalProfit = g.Sum(s => s.TotalProfit),
                ProductsSold = g.Sum(s => s.Items.Sum(i => i.Quantity)),
                TransactionCount = g.Count()
            })
            .OrderByDescending(x => x.Date)
            .ToList();
    }

    public async Task<IReadOnlyList<TopSellingProductDto>> GetTopSellingAsync(DateTime from, int count = 5, CancellationToken ct = default)
    {
        var raw = await _db.SaleItems
            .Where(si => si.Sale.CreatedAt >= from)
            .Select(si => new { si.ProductId, si.Quantity, si.Subtotal })
            .ToListAsync(ct);

        var grouped = raw
            .GroupBy(si => si.ProductId)
            .Select(g => new { ProductId = g.Key, Quantity = g.Sum(si => si.Quantity), Revenue = g.Sum(si => si.Subtotal) })
            .OrderByDescending(x => x.Quantity)
            .Take(count)
            .ToList();

        var productIds = grouped.Select(x => x.ProductId).ToList();
        var names = await _db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Name, ct);

        return grouped.Select(x => new TopSellingProductDto
        {
            ProductId = x.ProductId,
            ProductName = names.GetValueOrDefault(x.ProductId, "?"),
            TotalQuantitySold = x.Quantity,
            TotalRevenue = x.Revenue
        }).ToList();
    }

    public async Task<SalesComparisonDto> GetComparisonAsync(CancellationToken ct = default)
    {
        var today = DateTime.Today;
        var yesterday = today.AddDays(-1);

        var todaySales = await _db.Sales
            .Where(s => s.CreatedAt >= today && s.CreatedAt < today.AddDays(1))
            .ToListAsync(ct);

        var yesterdaySales = await _db.Sales
            .Where(s => s.CreatedAt >= yesterday && s.CreatedAt < today)
            .ToListAsync(ct);

        var prevMonth = today.AddMonths(-1);

        var currentLedger = await _db.MonthlyLedgers
            .FirstOrDefaultAsync(l => l.Year == today.Year && l.Month == today.Month, ct);

        var prevLedger = await _db.MonthlyLedgers
            .FirstOrDefaultAsync(l => l.Year == prevMonth.Year && l.Month == prevMonth.Month, ct);

        return new SalesComparisonDto
        {
            TodayRevenue = todaySales.Sum(s => s.Total),
            TodayProfit = todaySales.Sum(s => s.TotalProfit),
            YesterdayRevenue = yesterdaySales.Sum(s => s.Total),
            YesterdayProfit = yesterdaySales.Sum(s => s.TotalProfit),
            MonthRevenue = currentLedger?.Revenue ?? 0,
            MonthProfit = currentLedger?.Profit ?? 0,
            PrevMonthRevenue = prevLedger?.Revenue ?? 0,
            PrevMonthProfit = prevLedger?.Profit ?? 0
        };
    }
}

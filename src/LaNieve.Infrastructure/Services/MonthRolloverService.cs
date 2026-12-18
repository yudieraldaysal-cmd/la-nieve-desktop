using LaNieve.Core.Entities;
using LaNieve.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LaNieve.Infrastructure.Services;

public class MonthRolloverService
{
    public const string LastProcessedMonthKey = "LastProcessedMonth";

    private readonly LaNieveDbContext _db;

    public MonthRolloverService(LaNieveDbContext db) => _db = db;

    public async Task EnsureCurrentMonthAsync(CancellationToken ct = default)
    {
        var today = DateTime.Today;
        var currentKey = $"{today.Year:D4}-{today.Month:D2}";

        var setting = await _db.AppSettings
            .FirstOrDefaultAsync(s => s.Key == LastProcessedMonthKey, ct);

        if (setting is null)
        {
            setting = new AppSetting { Key = LastProcessedMonthKey, Value = currentKey };
            _db.AppSettings.Add(setting);
            await EnsureLedgerExistsAsync(today.Year, today.Month, 0, ct);
            await _db.SaveChangesAsync(ct);
            return;
        }

        if (setting.Value == currentKey)
        {
            await EnsureLedgerExistsAsync(today.Year, today.Month, 0, ct);
            await _db.SaveChangesAsync(ct);
            return;
        }

        if (DateTime.TryParseExact(setting.Value + "-01", "yyyy-MM-dd", null,
                System.Globalization.DateTimeStyles.None, out var lastDate))
        {
            var prevLedger = await _db.MonthlyLedgers
                .FirstOrDefaultAsync(l => l.Year == lastDate.Year && l.Month == lastDate.Month, ct);

            var carryProfit = prevLedger?.Profit ?? 0;
            if (prevLedger is not null)
                prevLedger.Profit = prevLedger.OpeningProfit + prevLedger.Revenue - prevLedger.Cost;

            await EnsureLedgerExistsAsync(today.Year, today.Month, carryProfit, ct);
        }
        else
        {
            await EnsureLedgerExistsAsync(today.Year, today.Month, 0, ct);
        }

        setting.Value = currentKey;
        await _db.SaveChangesAsync(ct);
    }

    private async Task EnsureLedgerExistsAsync(int year, int month, decimal openingProfit, CancellationToken ct)
    {
        var exists = await _db.MonthlyLedgers.AnyAsync(l => l.Year == year && l.Month == month, ct);
        if (exists) return;

        _db.MonthlyLedgers.Add(new MonthlyLedger
        {
            Year = year,
            Month = month,
            OpeningProfit = openingProfit,
            Revenue = 0,
            Cost = 0,
            Profit = openingProfit
        });
    }

    public async Task<MonthlyLedger> GetOrCreateCurrentLedgerAsync(CancellationToken ct = default)
    {
        await EnsureCurrentMonthAsync(ct);
        var today = DateTime.Today;
        return await _db.MonthlyLedgers
            .FirstAsync(l => l.Year == today.Year && l.Month == today.Month, ct);
    }

    public async Task AddSaleToLedgerAsync(decimal revenue, decimal cost, CancellationToken ct = default)
    {
        var ledger = await GetOrCreateCurrentLedgerAsync(ct);
        ledger.Revenue += revenue;
        ledger.Cost += cost;
        ledger.Profit = ledger.OpeningProfit + ledger.Revenue - ledger.Cost;
        await _db.SaveChangesAsync(ct);
    }
}

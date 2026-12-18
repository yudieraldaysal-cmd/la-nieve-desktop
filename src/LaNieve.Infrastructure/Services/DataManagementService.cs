using LaNieve.Core.Interfaces;
using LaNieve.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LaNieve.Infrastructure.Services;

public class DataManagementService : IDataManagementService
{
    private readonly LaNieveDbContext _db;
    private static readonly SemaphoreSlim _lock = new(1, 1);

    public DataManagementService(LaNieveDbContext db) => _db = db;

    public async Task ResetAllDataAsync(CancellationToken ct = default)
    {
        _db.SaleItems.RemoveRange(await _db.SaleItems.ToListAsync(ct));
        _db.Sales.RemoveRange(await _db.Sales.ToListAsync(ct));
        _db.StockMovements.RemoveRange(await _db.StockMovements.ToListAsync(ct));
        _db.Products.RemoveRange(await _db.Products.ToListAsync(ct));
        _db.Categories.RemoveRange(await _db.Categories.ToListAsync(ct));
        _db.MonthlyLedgers.RemoveRange(await _db.MonthlyLedgers.ToListAsync(ct));
        _db.AppSettings.RemoveRange(await _db.AppSettings.ToListAsync(ct));
        await _db.SaveChangesAsync(ct);
    }

    public async Task ExportBackupAsync(CancellationToken ct = default)
    {
        var backupDir = AppDomain.CurrentDomain.BaseDirectory;
        var backupPath = Path.Combine(backupDir, "LaNieve_backup.data");
        var escaped = backupPath.Replace("'", "''");
        await _db.Database.ExecuteSqlRawAsync($"VACUUM INTO '{escaped}'", ct);
    }

    public async Task ImportBackupAsync(CancellationToken ct = default)
    {
        var backupDir = AppDomain.CurrentDomain.BaseDirectory;
        var backupPath = Path.Combine(backupDir, "LaNieve_backup.data");
        if (!File.Exists(backupPath))
            throw new InvalidOperationException("No se encontro el archivo de respaldo.");

        await _lock.WaitAsync(ct);
        try
        {
            var mainPath = DatabasePaths.GetDatabasePath();
            await _db.Database.CloseConnectionAsync();

            var tmp = mainPath + ".import.tmp";
            File.Copy(backupPath, tmp, overwrite: true);
            File.Copy(tmp, mainPath, overwrite: true);
            File.Delete(tmp);
        }
        finally
        {
            _lock.Release();
        }
    }
}

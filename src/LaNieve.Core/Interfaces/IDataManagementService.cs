namespace LaNieve.Core.Interfaces;

public interface IDataManagementService
{
    Task ResetAllDataAsync(CancellationToken ct = default);
    Task ExportBackupAsync(CancellationToken ct = default);
    Task ImportBackupAsync(CancellationToken ct = default);
}

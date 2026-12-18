using LaNieve.Core.Dtos;

namespace LaNieve.Core.Interfaces;

public interface ISalesSummaryService
{
    Task<SalesSummaryDto> GetSummaryAsync(CancellationToken ct = default);
    Task EnsureMonthRolloverAsync(CancellationToken ct = default);
    Task<IReadOnlyList<DailySalesDto>> GetDailyHistoryAsync(int days = 30, CancellationToken ct = default);
    Task<SalesComparisonDto> GetComparisonAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TopSellingProductDto>> GetTopSellingAsync(DateTime from, int count = 5, CancellationToken ct = default);
}

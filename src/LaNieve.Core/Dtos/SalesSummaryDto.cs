namespace LaNieve.Core.Dtos;

public class SalesSummaryDto
{
    public decimal DailyRevenue { get; set; }
    public decimal DailyProfit { get; set; }
    public decimal MonthlyRevenue { get; set; }
    public decimal MonthlyProfit { get; set; }
    public decimal MonthlyOpeningProfit { get; set; }
    public DateTime Today { get; set; }
}

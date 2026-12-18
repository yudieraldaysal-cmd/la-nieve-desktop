namespace LaNieve.Core.Dtos;

public class SalesComparisonDto
{
    public decimal TodayRevenue { get; set; }
    public decimal TodayProfit { get; set; }
    public decimal YesterdayRevenue { get; set; }
    public decimal YesterdayProfit { get; set; }
    public decimal RevenueDayDiff => TodayRevenue - YesterdayRevenue;
    public decimal ProfitDayDiff => TodayProfit - YesterdayProfit;

    public decimal MonthRevenue { get; set; }
    public decimal MonthProfit { get; set; }
    public decimal PrevMonthRevenue { get; set; }
    public decimal PrevMonthProfit { get; set; }
    public decimal RevenueMonthDiff => MonthRevenue - PrevMonthRevenue;
    public decimal ProfitMonthDiff => MonthProfit - PrevMonthProfit;
}

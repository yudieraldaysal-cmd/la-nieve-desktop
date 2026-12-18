namespace LaNieve.Core.Dtos;

public class DailySalesDto
{
    public DateTime Date { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalProfit { get; set; }
    public int ProductsSold { get; set; }
    public int TransactionCount { get; set; }
}

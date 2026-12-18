namespace LaNieve.Core.Entities;

public class MonthlyLedger
{
    public int Id { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal OpeningProfit { get; set; }
    public decimal Revenue { get; set; }
    public decimal Cost { get; set; }
    public decimal Profit { get; set; }
}

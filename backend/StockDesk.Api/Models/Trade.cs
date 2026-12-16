namespace StockDesk.Api.Models;

public enum TradeSide { Buy, Sell }

/// <summary>One executed buy or sell, unique per broker by its ExternalId.</summary>
public class Trade
{
    public int Id { get; set; }
    public Broker Broker { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public Market Market { get; set; }
    public TradeSide Side { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public Currency Currency { get; set; }
    public DateTimeOffset ExecutedAt { get; set; }
    public string ExternalId { get; set; } = string.Empty;
}

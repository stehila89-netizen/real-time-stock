namespace StockDesk.Api.Models;

public enum Broker { Meitav, Colmex }

public enum Market { Tase, Us }

public enum Currency { Ils, Usd }

/// <summary>Quantity of one stock at one broker, with the average buy price in native currency.</summary>
public class Position
{
    public int Id { get; set; }
    public Broker Broker { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public Market Market { get; set; }
    public decimal Quantity { get; set; }
    public decimal AvgBuyPrice { get; set; }
    public Currency Currency { get; set; }
    public string? Sector { get; set; }
    public string? Country { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

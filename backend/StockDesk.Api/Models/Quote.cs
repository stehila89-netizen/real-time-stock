namespace StockDesk.Api.Models;

/// <summary>Last known price of one stock, in its native currency (TASE already converted from agorot to ILS).</summary>
public class Quote
{
    public int Id { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public Market Market { get; set; }
    public decimal Price { get; set; }
    public decimal PreviousClose { get; set; }
    public Currency Currency { get; set; }

    /// <summary>When the provider says the price is from. Always shown to the user.</summary>
    public DateTimeOffset AsOf { get; set; }

    /// <summary>Fake data from a stub provider; the UI labels it as demo.</summary>
    public bool IsStub { get; set; }

    /// <summary>The last refresh failed, so this is an older price kept on purpose.</summary>
    public bool IsStale { get; set; }
}

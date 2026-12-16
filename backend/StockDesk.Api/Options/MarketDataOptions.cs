namespace StockDesk.Api.Options;

public class MarketDataOptions
{
    public const string Section = "MarketData";
    public int PollIntervalSeconds { get; set; } = 60;
}

public class FinnhubOptions
{
    public const string Section = "Finnhub";

    /// <summary>Set with `dotnet user-secrets set "Finnhub:ApiKey" "&lt;key&gt;"`. Never in a file.</summary>
    public string ApiKey { get; set; } = string.Empty;
    public int MaxCallsPerMinute { get; set; } = 50;
}

public class FxOptions
{
    public const string Section = "Fx";

    /// <summary>Manual ILS per 1 USD for the MVP. 0 means not set yet.</summary>
    public decimal UsdIls { get; set; }
}

namespace StockDesk.Api.Dtos;

/// <summary>A held position. The price fields are null while no quote is stored for the symbol.</summary>
public record PositionDto(
    int Id,
    string Broker,
    string Symbol,
    string Market,
    decimal Quantity,
    decimal AvgBuyPrice,
    string Currency,
    string? Sector,
    string? Country,
    DateTimeOffset UpdatedAt,
    decimal? Price,
    decimal? Value,
    decimal? DayChangePercent,
    decimal? DayPnl,
    DateTimeOffset? QuoteAsOf,
    bool IsStub,
    bool IsStale);

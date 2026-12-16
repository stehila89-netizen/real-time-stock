namespace StockDesk.Api.Dtos;

public record QuoteDto(
    string Symbol,
    string Market,
    decimal Price,
    decimal PreviousClose,
    decimal DayChangePercent,
    string Currency,
    DateTimeOffset AsOf,
    bool IsStub,
    bool IsStale);

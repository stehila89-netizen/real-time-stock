namespace StockDesk.Api.Dtos;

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
    DateTimeOffset UpdatedAt);

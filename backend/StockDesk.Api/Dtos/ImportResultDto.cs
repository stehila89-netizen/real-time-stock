namespace StockDesk.Api.Dtos;

public record ImportResultDto(
    string Format,
    string Kind,
    int PositionsImported,
    int TradesImported,
    int TradesSkipped,
    IReadOnlyList<ImportRowErrorDto> Errors);

public record ImportRowErrorDto(int Line, string Message);

namespace StockDesk.Api.Dtos;

/// <summary>Standard error shape for every non-2xx response (error-handling skill).</summary>
public record ApiErrorDto(ApiErrorBodyDto Error, string RequestId);

public record ApiErrorBodyDto(string Code, string Message, object? Details = null);

namespace StockDesk.Api.Dtos;

public record RuleDto(
    int Id,
    string Type,
    string? Symbol,
    string? GroupKind,
    string? GroupValue,
    decimal Threshold,
    bool Enabled,
    DateTimeOffset CreatedAt);

/// <summary>Body of create and update. Type and group kind are the enum names (case-insensitive).</summary>
public record RuleRequestDto(
    string? Type,
    string? Symbol,
    string? GroupKind,
    string? GroupValue,
    decimal Threshold,
    bool Enabled = true);

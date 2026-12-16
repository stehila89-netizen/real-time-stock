namespace StockDesk.Api.Dtos;

/// <summary>One broken rule case, as a fact. Actual and Limit are percents; Actual is negative for drops.</summary>
public record ViolationDto(
    int RuleId,
    string RuleType,
    string Subject,
    decimal Actual,
    decimal Limit,
    string? GroupKind,
    bool IsStub)
{
    /// <summary>Identifies the violation across evaluations, so only real changes raise events.</summary>
    public string Key => $"{RuleId}|{Subject}";
}

/// <summary>A rule that could not be checked, with the reason code (never "fine").</summary>
public record NotCheckedDto(int RuleId, string Reason);

public record ViolationsDto(
    DateTimeOffset AsOf,
    IReadOnlyList<ViolationDto> Violations,
    IReadOnlyList<NotCheckedDto> NotChecked,
    int PositionsWithoutPrice);

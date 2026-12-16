namespace StockDesk.Api.Dtos;

/// <summary>Body of POST /api/rule/parse: the user's own sentence.</summary>
public record RuleParseRequestDto(string? Text);

/// <summary>A validated rule to preview. Saving it is a separate call to POST /api/rule.</summary>
public record RulePreviewDto(RuleRequestDto Rule);

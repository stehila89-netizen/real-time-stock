using StockDesk.Api.Dtos;

namespace StockDesk.Api.Services.RuleParsing;

public static class RuleParseCodes
{
    public const string Unclear = "rule_unclear";
    public const string UnknownSymbol = "rule_unknown_symbol";
    public const string ValueInvalid = "rule_value_invalid";
    public const string ParserUnavailable = "parser_unavailable";
}

/// <summary>A validated rule ready to preview, or an error code with a Hebrew message. Never both.</summary>
public record RuleParseResult(RuleRequestDto? Rule, string? ErrorCode = null, string? Message = null)
{
    public bool Succeeded => Rule is not null;
    public static RuleParseResult Fail(string code, string message) => new(null, code, message);
}

/// <summary>Turns the user's own sentence into a rule. It only translates; it saves nothing.</summary>
public interface IRuleParserService
{
    Task<RuleParseResult> ParseAsync(string text, CancellationToken ct);
}

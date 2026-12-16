using System.Text.Json;
using StockDesk.Api.Dtos;
using StockDesk.Api.Models;

namespace StockDesk.Api.Services.RuleParsing;

/// <summary>What the portfolio holds: the only names Claude's answer may refer to.</summary>
public record ParseContext(
    IReadOnlySet<string> Symbols,
    IReadOnlyList<string> Sectors,
    IReadOnlyList<string> Countries);

/// <summary>
/// Claude's answer is untrusted input. The schema is only a first filter: this class checks the shape,
/// the rule type, the symbol, the group name and the value range, and returns our own Hebrew message on failure.
/// </summary>
public static class RuleParseValidator
{
    private static readonly string[] Fields = ["outcome", "type", "symbol", "group_kind", "group_value", "threshold"];

    public const string UnclearMessage =
        "לא הצלחתי להפוך את המשפט לכלל. אפשר לנסח מחדש, למשל: \"לא יותר מ-10% מהתיק במניה אחת\".";

    public static RuleParseResult Validate(string? answer, ParseContext context)
    {
        if (string.IsNullOrWhiteSpace(answer))
            return RuleParseResult.Fail(RuleParseCodes.Unclear, UnclearMessage);

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(answer);
        }
        catch (JsonException)
        {
            return RuleParseResult.Fail(RuleParseCodes.Unclear, UnclearMessage);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return Fail(RuleParseCodes.Unclear, UnclearMessage);

            // Exactly the six fields: a missing or an extra one means the answer did not follow the schema.
            var names = root.EnumerateObject().Select(p => p.Name).ToList();
            if (names.Count != Fields.Length || Fields.Any(f => !names.Contains(f)))
                return Fail(RuleParseCodes.ValueInvalid, "התשובה לא תאמה את המבנה הצפוי. אפשר לנסח מחדש או להוסיף את הכלל ידנית.");

            if (!TryString(root, "outcome", out var outcome) || !TryString(root, "type", out var type)
                || !TryString(root, "symbol", out var symbol) || !TryString(root, "group_kind", out var groupKind)
                || !TryString(root, "group_value", out var groupValue)
                || root.GetProperty("threshold").ValueKind != JsonValueKind.Number
                || !root.GetProperty("threshold").TryGetDecimal(out var threshold))
                return Fail(RuleParseCodes.ValueInvalid, "התשובה לא תאמה את המבנה הצפוי. אפשר לנסח מחדש או להוסיף את הכלל ידנית.");

            if (outcome == RuleCatalog.OutcomeCannotMap)
                return Fail(RuleParseCodes.Unclear, UnclearMessage);
            if (outcome != RuleCatalog.OutcomeRule)
                return Fail(RuleParseCodes.ValueInvalid, "התשובה לא תאמה את המבנה הצפוי. אפשר לנסח מחדש או להוסיף את הכלל ידנית.");

            if (!RuleCatalog.TypeNames.Contains(type))
                return Fail(RuleParseCodes.Unclear, UnclearMessage);

            symbol = symbol.Trim().ToUpperInvariant();
            groupValue = groupValue.Trim();
            var isGroup = type == nameof(RuleType.MaxGroup);

            if (!isGroup && symbol.Length > 0 && !context.Symbols.Contains(symbol))
                return Fail(RuleParseCodes.UnknownSymbol, $"הסימול {symbol} לא נמצא בתיק");

            if (isGroup)
            {
                var known = groupKind switch
                {
                    nameof(GroupKind.Sector) => context.Sectors,
                    nameof(GroupKind.Country) => context.Countries,
                    _ => null,
                };
                if (known is not null)
                {
                    var match = known.FirstOrDefault(k => string.Equals(k, groupValue, StringComparison.OrdinalIgnoreCase));
                    if (match is null)
                        return Fail(RuleParseCodes.Unclear, "לא מצאתי בתיק סקטור או מדינה בשם הזה. אפשר לנסח מחדש עם שם מהתיק.");
                    groupValue = match;
                }
            }

            // Same checks the form uses, so a parsed rule is always one the user could have typed by hand.
            var request = new RuleRequestDto(
                type,
                isGroup || symbol.Length == 0 ? null : symbol,
                isGroup && groupKind != RuleCatalog.None ? groupKind : null,
                isGroup ? groupValue : null,
                threshold);

            var errors = RuleService.Validate(request, out var rule);
            if (errors.Count > 0 || rule is null)
                return Fail(RuleParseCodes.ValueInvalid, errors.FirstOrDefault() ?? UnclearMessage);

            return new RuleParseResult(new RuleRequestDto(
                rule.Type.ToString(), rule.Symbol, rule.GroupKind?.ToString(), rule.GroupValue, rule.Threshold));
        }
    }

    private static RuleParseResult Fail(string code, string message) => RuleParseResult.Fail(code, message);

    private static bool TryString(JsonElement root, string name, out string value)
    {
        var element = root.GetProperty(name);
        value = element.ValueKind == JsonValueKind.String ? element.GetString() ?? string.Empty : string.Empty;
        return element.ValueKind == JsonValueKind.String;
    }
}

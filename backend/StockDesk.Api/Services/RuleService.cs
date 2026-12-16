using System.Text.RegularExpressions;
using StockDesk.Api.Dtos;
using StockDesk.Api.Models;
using StockDesk.Api.Repositories;

namespace StockDesk.Api.Services;

public partial class RuleService(
    IRuleRepository rules,
    IViolationNotifier notifier,
    TimeProvider clock) : IRuleService
{
    public const int MaxRules = 100;
    public const decimal MaxThreshold = 100m;

    [GeneratedRegex("^[A-Z0-9][A-Z0-9._-]{0,19}$")]
    private static partial Regex SymbolPattern();

    public async Task<IReadOnlyList<RuleDto>> ListAsync(CancellationToken ct) =>
        (await rules.ListAsync(ct)).Select(ToDto).ToList();

    public async Task<RuleResult> CreateAsync(RuleRequestDto request, CancellationToken ct)
    {
        var errors = Validate(request, out var rule);
        if (errors.Count == 0 && (await rules.ListAsync(ct)).Count >= MaxRules)
            errors.Add($"אי אפשר להגדיר יותר מ-{MaxRules} כללים");
        if (errors.Count > 0)
            return new RuleResult(null, errors);

        rule!.CreatedAt = clock.GetUtcNow();
        await rules.AddAsync(rule, ct);
        await notifier.RefreshAsync(ct);
        return new RuleResult(ToDto(rule), []);
    }

    public async Task<RuleResult> UpdateAsync(int id, RuleRequestDto request, CancellationToken ct)
    {
        var existing = await rules.FindAsync(id, ct);
        if (existing is null)
            return new RuleResult(null, [], NotFound: true);

        var errors = Validate(request, out var changes);
        if (errors.Count > 0)
            return new RuleResult(null, errors);

        existing.Type = changes!.Type;
        existing.Symbol = changes.Symbol;
        existing.GroupKind = changes.GroupKind;
        existing.GroupValue = changes.GroupValue;
        existing.Threshold = changes.Threshold;
        existing.Enabled = changes.Enabled;
        await rules.SaveAsync(ct);
        await notifier.RefreshAsync(ct);
        return new RuleResult(ToDto(existing), []);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var deleted = await rules.DeleteAsync(id, ct);
        if (deleted)
            await notifier.RefreshAsync(ct);
        return deleted;
    }

    /// <summary>Checks a request against its type. Messages are Hebrew and safe to show.</summary>
    internal static List<string> Validate(RuleRequestDto request, out Rule? rule)
    {
        var errors = new List<string>();
        rule = null;

        if (!Enum.TryParse<RuleType>(request.Type, true, out var type) || !Enum.IsDefined(type) || IsNumber(request.Type))
        {
            errors.Add("סוג הכלל לא מוכר");
            return errors;
        }

        if (request.Threshold <= 0 || request.Threshold > MaxThreshold)
            errors.Add("הסף חייב להיות אחוז בין 0 ל-100");
        else if (decimal.Round(request.Threshold, 4) != request.Threshold)
            errors.Add("הסף יכול להכיל עד 4 ספרות אחרי הנקודה");

        string? symbol = null;
        GroupKind? groupKind = null;
        string? groupValue = null;

        if (type == RuleType.MaxGroup)
        {
            if (!string.IsNullOrWhiteSpace(request.Symbol))
                errors.Add("כלל על קבוצה לא מקבל סימול");
            if (!Enum.TryParse<GroupKind>(request.GroupKind, true, out var kind) || !Enum.IsDefined(kind) || IsNumber(request.GroupKind))
                errors.Add("יש לבחור סקטור, מדינה או מטבע");
            else
                groupKind = kind;
            groupValue = request.GroupValue?.Trim();
            if (string.IsNullOrEmpty(groupValue))
                errors.Add("יש להזין את שם הקבוצה");
            else if (groupValue.Length > 100)
                errors.Add("שם הקבוצה ארוך מדי");
            else if (groupKind == GroupKind.Currency && !Enum.TryParse<Currency>(groupValue, true, out _))
                errors.Add("מטבע לא מוכר (Ils או Usd)");
            else if (groupKind == GroupKind.Currency)
                groupValue = Enum.Parse<Currency>(groupValue, true).ToString();
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(request.GroupKind) || !string.IsNullOrWhiteSpace(request.GroupValue))
                errors.Add("כלל על מניה לא מקבל קבוצה");
            symbol = string.IsNullOrWhiteSpace(request.Symbol) ? null : request.Symbol.Trim().ToUpperInvariant();
            if (symbol is not null && !SymbolPattern().IsMatch(symbol))
                errors.Add("הסימול אינו תקין");
        }

        if (errors.Count > 0)
            return errors;

        rule = new Rule
        {
            Type = type,
            Symbol = symbol,
            GroupKind = groupKind,
            GroupValue = groupValue,
            Threshold = request.Threshold,
            Enabled = request.Enabled,
        };
        return errors;
    }

    private static bool IsNumber(string? text) => int.TryParse(text, out _);

    private static RuleDto ToDto(Rule r) => new(
        r.Id, r.Type.ToString(), r.Symbol, r.GroupKind?.ToString(), r.GroupValue, r.Threshold, r.Enabled, r.CreatedAt);
}

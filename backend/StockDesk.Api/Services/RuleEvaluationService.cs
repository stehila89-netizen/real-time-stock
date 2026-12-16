using Microsoft.Extensions.Options;
using StockDesk.Api.Dtos;
using StockDesk.Api.Options;
using StockDesk.Api.Repositories;
using StockDesk.Api.Services.Rules;

namespace StockDesk.Api.Services;

public class RuleEvaluationService(
    IRuleRepository rules,
    IPositionRepository positions,
    IQuoteRepository quotes,
    IOptions<FxOptions> fx,
    IEnumerable<IRuleEvaluator> evaluators,
    TimeProvider clock) : IRuleEvaluationService
{
    public async Task<ViolationsDto> EvaluateAsync(CancellationToken ct)
    {
        var snapshot = PortfolioSnapshot.Build(
            await positions.ListAsync(ct), await quotes.ListAsync(ct), fx.Value.UsdIls);
        var byType = evaluators.ToDictionary(e => e.Type);

        var violations = new List<ViolationDto>();
        var notChecked = new List<NotCheckedDto>();

        foreach (var rule in (await rules.ListAsync(ct)).Where(r => r.Enabled))
        {
            if (!byType.TryGetValue(rule.Type, out var evaluator))
                continue;
            var evaluation = evaluator.Evaluate(rule, snapshot);
            if (evaluation.NotCheckedReason is { } reason)
            {
                notChecked.Add(new NotCheckedDto(rule.Id, reason));
                continue;
            }
            violations.AddRange(evaluation.Violations.Select(v => new ViolationDto(
                rule.Id, rule.Type.ToString(), v.Subject, v.Actual, rule.Threshold,
                rule.GroupKind?.ToString(), v.IsStub)));
        }

        return new ViolationsDto(clock.GetUtcNow(), violations, notChecked, snapshot.PositionsWithoutPrice);
    }
}

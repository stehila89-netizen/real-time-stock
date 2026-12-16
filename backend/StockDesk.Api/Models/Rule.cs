namespace StockDesk.Api.Models;

public enum RuleType { MaxPosition, MaxGroup, Drawdown, DailyChange }

public enum GroupKind { Sector, Country, Currency }

/// <summary>
/// One of the user's own rules. Thresholds are positive percents: "max X%" for MaxPosition and MaxGroup,
/// "a drop of X% or more" for Drawdown and DailyChange. Violations are computed from rules, never stored.
/// </summary>
public class Rule
{
    public int Id { get; set; }
    public RuleType Type { get; set; }

    /// <summary>Optional for MaxPosition, Drawdown and DailyChange: null means every stock.</summary>
    public string? Symbol { get; set; }

    /// <summary>MaxGroup only.</summary>
    public GroupKind? GroupKind { get; set; }

    /// <summary>MaxGroup only: a sector name, a country name or a currency code (Ils, Usd).</summary>
    public string? GroupValue { get; set; }

    public decimal Threshold { get; set; }
    public bool Enabled { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
}

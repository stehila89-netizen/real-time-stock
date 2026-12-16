using Microsoft.Extensions.Options;
using StockDesk.Api.Options;
using StockDesk.Api.Repositories;

namespace StockDesk.Api.Services.RuleParsing;

/// <summary>
/// Builds the request (fixed system prompt, the sentence as data, the portfolio's sector and country names),
/// asks Claude, and validates the answer. Nothing is saved here and nothing from Claude reaches the screen as text.
/// </summary>
public class ClaudeRuleParserService(
    IClaudeMessageClient client,
    IPositionRepository positions,
    IOptions<AnthropicOptions> options,
    ILogger<ClaudeRuleParserService> logger) : IRuleParserService
{
    private const int MaxGroupNames = 50;
    private const int MaxNameLength = 100;

    public const string UnavailableMessage =
        "שירות התרגום לא זמין כרגע. אפשר להוסיף את הכלל ידנית בטופס.";

    public async Task<RuleParseResult> ParseAsync(string text, CancellationToken ct)
    {
        var context = await BuildContextAsync(ct);
        var settings = options.Value;
        var request = new ClaudeRequest(settings.Model, RuleCatalog.BuildSystemPrompt(), BuildUserMessage(text, context), settings.MaxTokens);

        RuleParseResult result;
        try
        {
            var answer = await client.CompleteJsonAsync(request, ct);
            result = RuleParseValidator.Validate(answer, context);
        }
        catch (ClaudeUnavailableException ex)
        {
            // The reason is a short code or an exception type name: never the sentence, the answer or the key.
            logger.LogWarning("Rule parser unavailable: {Reason}", ex.Message);
            return RuleParseResult.Fail(RuleParseCodes.ParserUnavailable, UnavailableMessage);
        }

        logger.LogInformation("Rule parse outcome: {Outcome}", result.ErrorCode ?? "ok");
        return result;
    }

    private async Task<ParseContext> BuildContextAsync(CancellationToken ct)
    {
        var all = await positions.ListAsync(ct);
        return new ParseContext(
            all.Select(p => p.Symbol.Trim().ToUpperInvariant()).ToHashSet(),
            Names(all.Select(p => p.Sector)),
            Names(all.Select(p => p.Country)));
    }

    private static List<string> Names(IEnumerable<string?> values) =>
        values.Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v!.Trim())
            .Where(v => v.Length <= MaxNameLength)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(v => v, StringComparer.Ordinal)
            .Take(MaxGroupNames)
            .ToList();

    /// <summary>The only content sent: the sentence and the names of sectors and countries. No amounts, no symbols.</summary>
    internal static string BuildUserMessage(string text, ParseContext context)
    {
        var groups = context.Sectors.Select(s => $"sector: {Escape(s)}")
            .Concat(context.Countries.Select(c => $"country: {Escape(c)}"));
        return $"<known_groups>\n{string.Join("\n", groups)}\n</known_groups>\n<request>{Escape(text.Trim())}</request>";
    }

    // The sentence cannot close its own tag and open new instructions.
    private static string Escape(string value) => value.Replace('<', '‹').Replace('>', '›');
}

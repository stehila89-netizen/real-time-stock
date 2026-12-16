using Microsoft.AspNetCore.Mvc;
using StockDesk.Api.Dtos;
using StockDesk.Api.Services;
using StockDesk.Api.Services.RuleParsing;

namespace StockDesk.Api.Controllers;

[ApiController]
[Route("api/rule")]
public class RuleController(IRuleService rules, IRuleParserService parser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RuleDto>>> List(CancellationToken ct) =>
        Ok(await rules.ListAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] RuleRequestDto request, CancellationToken ct)
    {
        var result = await rules.CreateAsync(request, ct);
        return result.Succeeded ? StatusCode(StatusCodes.Status201Created, result.Rule) : Invalid(result);
    }

    public const int MaxParseTextLength = 500;

    /// <summary>Translates the user's sentence into a rule preview. Saves nothing.</summary>
    [HttpPost("parse")]
    public async Task<IActionResult> Parse([FromBody] RuleParseRequestDto request, CancellationToken ct)
    {
        var text = request.Text?.Trim();
        if (string.IsNullOrEmpty(text))
            return Failure(StatusCodes.Status422UnprocessableEntity, RuleParseCodes.Unclear, "יש לכתוב את הכלל במילים שלך");
        if (text.Length > MaxParseTextLength)
            return Failure(StatusCodes.Status422UnprocessableEntity, RuleParseCodes.ValueInvalid, $"המשפט ארוך מדי (עד {MaxParseTextLength} תווים)");

        var result = await parser.ParseAsync(text, ct);
        if (result.Succeeded)
            return Ok(new RulePreviewDto(result.Rule!));

        var status = result.ErrorCode == RuleParseCodes.ParserUnavailable
            ? StatusCodes.Status503ServiceUnavailable
            : StatusCodes.Status422UnprocessableEntity;
        return Failure(status, result.ErrorCode!, result.Message!);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] RuleRequestDto request, CancellationToken ct)
    {
        var result = await rules.UpdateAsync(id, request, ct);
        if (result.NotFound)
            return NotFound();
        return result.Succeeded ? Ok(result.Rule) : Invalid(result);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await rules.DeleteAsync(id, ct) ? NoContent() : NotFound();

    private ObjectResult NotFound() =>
        StatusCode(StatusCodes.Status404NotFound,
            new ApiErrorDto(new ApiErrorBodyDto("not_found", "הכלל לא נמצא"), HttpContext.TraceIdentifier));

    private ObjectResult Failure(int status, string code, string message) =>
        StatusCode(status, new ApiErrorDto(new ApiErrorBodyDto(code, message), HttpContext.TraceIdentifier));

    private ObjectResult Invalid(RuleResult result) =>
        StatusCode(StatusCodes.Status422UnprocessableEntity,
            new ApiErrorDto(
                new ApiErrorBodyDto("validation_failed", result.Errors[0], new { errors = result.Errors }),
                HttpContext.TraceIdentifier));
}

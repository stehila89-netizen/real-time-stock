using Microsoft.AspNetCore.Mvc;
using StockDesk.Api.Dtos;
using StockDesk.Api.Services;

namespace StockDesk.Api.Controllers;

[ApiController]
[Route("api/rule")]
public class RuleController(IRuleService rules) : ControllerBase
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

    private ObjectResult Invalid(RuleResult result) =>
        StatusCode(StatusCodes.Status422UnprocessableEntity,
            new ApiErrorDto(
                new ApiErrorBodyDto("validation_failed", result.Errors[0], new { errors = result.Errors }),
                HttpContext.TraceIdentifier));
}

using Microsoft.AspNetCore.Mvc;
using StockDesk.Api.Dtos;
using StockDesk.Api.Services;

namespace StockDesk.Api.Controllers;

[ApiController]
[Route("api/violation")]
public class ViolationController(IRuleEvaluationService evaluation) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ViolationsDto>> Get(CancellationToken ct) =>
        Ok(await evaluation.EvaluateAsync(ct));
}

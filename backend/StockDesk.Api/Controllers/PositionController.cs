using Microsoft.AspNetCore.Mvc;
using StockDesk.Api.Dtos;
using StockDesk.Api.Services;

namespace StockDesk.Api.Controllers;

[ApiController]
[Route("api/position")]
public class PositionController(IPositionService positions) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PositionDto>>> List(CancellationToken ct) =>
        Ok(await positions.ListAsync(ct));
}

using Microsoft.AspNetCore.Mvc;
using StockDesk.Api.Dtos;
using StockDesk.Api.Services;

namespace StockDesk.Api.Controllers;

[ApiController]
[Route("api/portfolio")]
public class PortfolioController(IPortfolioService portfolio) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PortfolioDto>> Get(CancellationToken ct) =>
        Ok(await portfolio.GetAsync(ct));
}

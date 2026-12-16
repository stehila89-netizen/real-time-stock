using Microsoft.AspNetCore.Mvc;
using StockDesk.Api.Dtos;
using StockDesk.Api.Services;

namespace StockDesk.Api.Controllers;

[ApiController]
[Route("api/quote")]
public class QuoteController(IQuoteService quotes) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<QuoteDto>>> List(CancellationToken ct) =>
        Ok(await quotes.ListAsync(ct));
}

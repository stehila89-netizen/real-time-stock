using Microsoft.AspNetCore.Mvc;

namespace StockDesk.Api.Controllers;

[ApiController]
[Route("api/health")]
public class HealthController(IHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok", environment = environment.EnvironmentName });
}

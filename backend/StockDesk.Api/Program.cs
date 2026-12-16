using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StockDesk.Api.Dtos;
using StockDesk.Api.Hubs;
using StockDesk.Api.Infrastructure;
using StockDesk.Api.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    // Model-binding failures use the standard error shape too, never ASP.NET's ProblemDetails.
    options.InvalidModelStateResponseFactory = context => new ObjectResult(
        new ApiErrorDto(new ApiErrorBodyDto("bad_request", "הבקשה אינה תקינה"), context.HttpContext.TraceIdentifier))
    {
        StatusCode = StatusCodes.Status400BadRequest,
    };
});
builder.Services.AddSignalR();
builder.Services.AddStockDesk(builder.Configuration);
if (builder.Environment.IsEnvironment("E2E"))
    builder.Services.AddSingleton<StockDesk.Api.Services.RuleParsing.IClaudeMessageClient, E2eClaudeMessageClient>();

// Uploads stay in memory: ASP.NET would otherwise spill files over 64 KB to a temp file on disk.
builder.Services.Configure<FormOptions>(options =>
{
    options.MemoryBufferThreshold = 6 * 1024 * 1024;
    options.MultipartBodyLengthLimit = 6 * 1024 * 1024;
});

var app = builder.Build();

app.UseStandardErrors();
app.UseCors(ServiceCollectionExtensions.FrontendCorsPolicy);
app.MapControllers();
app.MapHub<LiveHub>("/hub/live");

// The e2e suite runs the API in the "E2E" environment against its own throwaway database.
// The guard makes it impossible to wipe the real database by mistake.
if (app.Environment.IsEnvironment("E2E"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<StockDeskDbContext>();
    var name = db.Database.GetDbConnection().Database;
    if (!name.EndsWith("_E2E", StringComparison.Ordinal))
        throw new InvalidOperationException("The E2E environment may only use a database whose name ends with _E2E.");
    db.Database.EnsureDeleted();
    db.Database.Migrate();
}

app.Run();

// Lets the integration tests reference the entry point.
public partial class Program;

using StockDesk.Api.Hubs;
using StockDesk.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddStockDesk(builder.Configuration);

var app = builder.Build();

app.UseStandardErrors();
app.UseCors(ServiceCollectionExtensions.FrontendCorsPolicy);
app.MapControllers();
app.MapHub<LiveHub>("/hub/live");

app.Run();

// Lets the integration tests reference the entry point.
public partial class Program;

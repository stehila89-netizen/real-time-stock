using Microsoft.AspNetCore.SignalR;

namespace StockDesk.Api.Hubs;

/// <summary>Server-to-client push only. Events: PortfolioChanged (more arrive with later plans).</summary>
public class LiveHub : Hub
{
}

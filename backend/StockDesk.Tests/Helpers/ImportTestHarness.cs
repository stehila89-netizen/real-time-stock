using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StockDesk.Api.Hubs;
using StockDesk.Api.Parsers;
using StockDesk.Api.Repositories;
using StockDesk.Api.Services;

namespace StockDesk.Tests.Helpers;

/// <summary>An ImportService wired to real repositories on an in-memory database and a recording hub.</summary>
public sealed class ImportTestHarness : IDisposable
{
    public StockDeskDbContext Db { get; }
    public FakeHubContext Hub { get; } = new();
    public FakeViolationNotifier Violations { get; } = new();
    public ListLogger<ImportService> Log { get; } = new();
    public ImportService Service { get; }

    public ImportTestHarness()
    {
        var options = new DbContextOptionsBuilder<StockDeskDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        Db = new StockDeskDbContext(options);
        Service = new ImportService(
            [new GenericCsvImportParser()],
            new PositionRepository(Db),
            new TradeRepository(Db),
            Hub,
            Violations,
            TimeProvider.System,
            Log);
    }

    public Task<StockDesk.Api.Dtos.ImportResultDto> Import(string fileName, Stream file, ImportFormat? format = null) =>
        Service.ImportAsync(fileName, file, format, CancellationToken.None);

    public void Dispose() => Db.Dispose();
}

public sealed class FakeHubContext : IHubContext<LiveHub>
{
    private readonly FakeClients _clients = new();
    public IReadOnlyList<string> Sent => _clients.Proxy.Sent;
    public IHubClients Clients => _clients;
    public IGroupManager Groups => throw new NotSupportedException();

    private sealed class FakeClients : IHubClients
    {
        public FakeProxy Proxy { get; } = new();
        public IClientProxy All => Proxy;
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => Proxy;
        public IClientProxy Client(string connectionId) => Proxy;
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => Proxy;
        public IClientProxy Group(string groupName) => Proxy;
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => Proxy;
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => Proxy;
        public IClientProxy User(string userId) => Proxy;
        public IClientProxy Users(IReadOnlyList<string> userIds) => Proxy;
    }

    private sealed class FakeProxy : IClientProxy
    {
        public List<string> Sent { get; } = [];

        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
        {
            Sent.Add(method);
            return Task.CompletedTask;
        }
    }
}

public sealed class ListLogger<T> : ILogger<T>
{
    public List<string> Messages { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Messages.Add($"{logLevel}: {formatter(state, exception)}");
}

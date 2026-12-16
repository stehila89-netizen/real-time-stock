using StockDesk.Api.Models;
using StockDesk.Api.Repositories;
using StockDesk.Api.Services;

namespace StockDesk.Tests.Services;

public class PortfolioServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private sealed class FakePositionRepository(params Position[] items) : IPositionRepository
    {
        public Task<IReadOnlyList<Position>> ListAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Position>>(items);

        public Task ReplaceForBrokersAsync(IReadOnlyCollection<Position> positions, CancellationToken ct) =>
            throw new NotSupportedException();
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task Empty_portfolio_has_no_positions_totals_or_exposure()
    {
        var service = new PortfolioService(new FakePositionRepository(), new FixedClock());

        var result = await service.GetAsync(CancellationToken.None);

        Assert.Equal(Now, result.AsOf);
        Assert.Equal(0, result.PositionCount);
        Assert.Empty(result.Totals);
        Assert.Empty(result.Exposure.Stock);
        Assert.Empty(result.Exposure.Sector);
        Assert.Empty(result.Exposure.Country);
        Assert.Empty(result.Exposure.Currency);
    }

    [Fact]
    public async Task Position_count_comes_from_the_repository()
    {
        var repo = new FakePositionRepository(
            new Position { Symbol = "AAPL", Market = Market.Us, Currency = Currency.Usd },
            new Position { Symbol = "TEVA", Market = Market.Tase, Currency = Currency.Ils });
        var service = new PortfolioService(repo, new FixedClock());

        var result = await service.GetAsync(CancellationToken.None);

        Assert.Equal(2, result.PositionCount);
    }
}

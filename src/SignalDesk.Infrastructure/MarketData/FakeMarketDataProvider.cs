using SignalDesk.Application.Ports;
using SignalDesk.Domain.Market;

namespace SignalDesk.Infrastructure.MarketData;

public sealed class FakeMarketDataProvider : IMarketDataProvider
{
    public Task<IReadOnlyList<PriceQuote>> GetQuotesAsync(
        IEnumerable<string> symbols,
        CancellationToken cancellationToken = default)
    {
        var list = symbols
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(s => new PriceQuote(
                Symbol: s.ToUpperInvariant(),
                LastPrice: FakePrice(s),
                Currency: "USD",
                AsOf: DateTimeOffset.UtcNow))
            .ToList();

        return Task.FromResult<IReadOnlyList<PriceQuote>>(list);
    }

    private static decimal FakePrice(string symbol)
    {
        var h = symbol.GetHashCode(StringComparison.Ordinal);
        return (Math.Abs(h) % 100_000) / 100m + 1m;
    }
}

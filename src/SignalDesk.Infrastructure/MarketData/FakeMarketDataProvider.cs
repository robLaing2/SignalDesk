using SignalDesk.Application.Ports;
using SignalDesk.Core.Market;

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
            .Select(s =>
            {
                var last = FakePrice(s);
                var h = s.GetHashCode(StringComparison.Ordinal);
                var drift = (Math.Abs(h) % 50) / 10_000m;
                var prev = last / (1m + drift);
                return new PriceQuote(
                    Symbol: s.ToUpperInvariant(),
                    LastPrice: last,
                    Currency: "USD",
                    AsOf: DateTimeOffset.UtcNow,
                    PreviousClose: prev);
            })
            .ToList();

        return Task.FromResult<IReadOnlyList<PriceQuote>>(list);
    }

    public Task<IReadOnlyList<PriceHistoryPoint>> GetPriceHistoryAsync(
        string symbol,
        CancellationToken cancellationToken = default)
    {
        var sym = symbol.Trim();
        if (sym.Length == 0)
            return Task.FromResult<IReadOnlyList<PriceHistoryPoint>>(Array.Empty<PriceHistoryPoint>());

        var rng = new Random(sym.GetHashCode(StringComparison.OrdinalIgnoreCase));
        var list = new List<PriceHistoryPoint>(60);
        var p = FakePrice(sym);
        for (var i = 59; i >= 0; i--)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var d = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-i));
            p += (decimal)(rng.NextDouble() - 0.48) * (p * 0.02m + 0.5m);
            if (p < 0.01m) p = 0.01m;
            list.Add(new PriceHistoryPoint(new DateTimeOffset(d, TimeOnly.MinValue, TimeSpan.Zero), p));
        }

        return Task.FromResult<IReadOnlyList<PriceHistoryPoint>>(list);
    }

    private static decimal FakePrice(string symbol)
    {
        var h = symbol.GetHashCode(StringComparison.Ordinal);
        return (Math.Abs(h) % 100_000) / 100m + 1m;
    }
}

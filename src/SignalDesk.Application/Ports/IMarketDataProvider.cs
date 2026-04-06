using SignalDesk.Domain.Market;

namespace SignalDesk.Application.Ports;

public interface IMarketDataProvider
{
    Task<IReadOnlyList<PriceQuote>> GetQuotesAsync(
        IEnumerable<string> symbols,
        CancellationToken cancellationToken = default);
}

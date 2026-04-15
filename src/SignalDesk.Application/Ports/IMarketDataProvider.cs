using SignalDesk.Core.Market;

namespace SignalDesk.Application.Ports;

public interface IMarketDataProvider
{
    Task<IReadOnlyList<PriceQuote>> GetQuotesAsync(
        IEnumerable<string> symbols,
        CancellationToken cancellationToken = default);

    /// <summary>Daily (or synthetic) closes for sparkline charts, oldest first.</summary>
    Task<IReadOnlyList<PriceHistoryPoint>> GetPriceHistoryAsync(
        string symbol,
        CancellationToken cancellationToken = default);
}

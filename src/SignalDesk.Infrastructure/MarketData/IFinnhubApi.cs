using Refit;
using SignalDesk.Infrastructure.MarketData.Models;

namespace SignalDesk.Infrastructure.MarketData;

public interface IFinnhubApi
{
    [Get("/quote")]
    Task<FinnhubQuoteResponse> GetQuoteAsync(
        [Query] string symbol,
        [Query] string token,
        CancellationToken cancellationToken = default);

    [Get("/stock/candle")]
    Task<FinnhubCandleResponse> GetCandleAsync(
        [Query] string symbol,
        [Query] string resolution,
        [Query] long from,
        [Query] long to,
        [Query] string token,
        CancellationToken cancellationToken = default);
}

using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Refit;
using SignalDesk.Application.Ports;
using SignalDesk.Core.Market;
using SignalDesk.Infrastructure.MarketData.Models;

namespace SignalDesk.Infrastructure.MarketData;

public sealed class FinnhubMarketDataProvider(
    IFinnhubApi api,
    IOptions<FinnhubOptions> options,
    ILogger<FinnhubMarketDataProvider> logger) : IMarketDataProvider
{
    private readonly FinnhubOptions _options = options.Value;

    public async Task<IReadOnlyList<PriceQuote>> GetQuotesAsync(
        IEnumerable<string> symbols,
        CancellationToken cancellationToken = default)
    {
        var key = _options.ApiKey.Trim();
        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException("Finnhub:ApiKey is not configured.");

        var distinct = symbols
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var results = new List<PriceQuote>(distinct.Count);
        foreach (var sym in distinct)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var quote = await FetchQuoteAsync(key, sym.ToUpperInvariant(), cancellationToken)
                .ConfigureAwait(false);
            if (quote is not null)
                results.Add(quote);
        }

        return results;
    }

    public async Task<IReadOnlyList<PriceHistoryPoint>> GetPriceHistoryAsync(
        string symbol,
        CancellationToken cancellationToken = default)
    {
        var key = _options.ApiKey.Trim();
        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException("Finnhub:ApiKey is not configured.");

        var sym = symbol.Trim().ToUpperInvariant();
        if (sym.Length == 0)
            return Array.Empty<PriceHistoryPoint>();

        var to = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var from = DateTimeOffset.UtcNow.AddDays(-150).ToUnixTimeSeconds();

        try
        {
            var response = await api
                .GetCandleAsync(sym, "D", from, to, key, cancellationToken)
                .ConfigureAwait(false);

            if (!string.IsNullOrEmpty(response.Error))
            {
                return Array.Empty<PriceHistoryPoint>();
            }

            if (response.Status != "ok" || response.Close == null || response.Timestamp == null)
                return Array.Empty<PriceHistoryPoint>();

            var n = Math.Min(response.Close.Length, response.Timestamp.Length);
            if (n == 0)
                return Array.Empty<PriceHistoryPoint>();

            var list = new List<PriceHistoryPoint>(n);
            for (var i = 0; i < n; i++)
            {
                list.Add(new PriceHistoryPoint(
                    DateTimeOffset.FromUnixTimeSeconds(response.Timestamp[i]),
                    response.Close[i]));
            }

            list.Sort((a, b) => a.AsOf.CompareTo(b.AsOf));
            return list;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ApiException ex) when (ex.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized)
        {
            // Stock candles require a paid Finnhub plan; free keys return 403.
            logger.LogDebug(
                "Finnhub candles not available for {Symbol} (HTTP {Status}). Sparkline will use quote fallback.",
                sym,
                (int)ex.StatusCode);
            return Array.Empty<PriceHistoryPoint>();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Finnhub candle request failed for {Symbol}", sym);
            return Array.Empty<PriceHistoryPoint>();
        }
    }

    private async Task<PriceQuote?> FetchQuoteAsync(
        string token,
        string symbol,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await api
                .GetQuoteAsync(symbol, token, cancellationToken)
                .ConfigureAwait(false);

            if (!string.IsNullOrEmpty(response.Error))
            {
                logger.LogWarning("Finnhub error for {Symbol}: {Error}", symbol, response.Error);
                return null;
            }

            var current = response.CurrentPrice;

            if (current == 0m)
            {
                current = response.PreviousClose;
            }

            if (current == 0m)
            {
                logger.LogWarning("Finnhub returned no price for {Symbol}", symbol);
                return null;
            }

            var asOf = response.Timestamp > 0
                ? DateTimeOffset.FromUnixTimeSeconds(response.Timestamp)
                : DateTimeOffset.UtcNow;

            var prevClose = response.PreviousClose > 0m ? response.PreviousClose : (decimal?)null;

            return new PriceQuote(symbol, current, "USD", asOf, prevClose);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Finnhub request failed for {Symbol}", symbol);
            return null;
        }
    }
}

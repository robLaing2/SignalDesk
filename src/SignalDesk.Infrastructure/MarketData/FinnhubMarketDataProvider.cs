using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SignalDesk.Application.Ports;
using SignalDesk.Domain.Market;

namespace SignalDesk.Infrastructure.MarketData;

public sealed class FinnhubMarketDataProvider(
    IHttpClientFactory httpClientFactory,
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

        var client = httpClientFactory.CreateClient("Finnhub");
        var distinct = symbols
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var results = new List<PriceQuote>(distinct.Count);
        foreach (var sym in distinct)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var quote = await FetchQuoteAsync(client, key, sym.ToUpperInvariant(), cancellationToken)
                .ConfigureAwait(false);
            if (quote is not null)
                results.Add(quote);
        }

        return results;
    }

    private async Task<PriceQuote?> FetchQuoteAsync(
        HttpClient client,
        string token,
        string symbol,
        CancellationToken cancellationToken)
    {
        var url =
            $"quote?symbol={Uri.EscapeDataString(symbol)}&token={Uri.EscapeDataString(token)}";

        try
        {
            using var response = await client
                .GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Finnhub HTTP {Status} for {Symbol}: {Body}",
                    (int)response.StatusCode,
                    symbol,
                    body);
                return null;
            }

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            if (root.TryGetProperty("error", out var err))
            {
                logger.LogWarning("Finnhub error for {Symbol}: {Error}", symbol, err.GetString());
                return null;
            }

            var current = root.TryGetProperty("c", out var cEl) && cEl.ValueKind == JsonValueKind.Number
                ? cEl.GetDecimal()
                : 0m;

            if (current == 0m &&
                root.TryGetProperty("pc", out var pcEl) &&
                pcEl.ValueKind == JsonValueKind.Number)
            {
                current = pcEl.GetDecimal();
            }

            if (current == 0m)
            {
                logger.LogWarning("Finnhub returned no price for {Symbol}", symbol);
                return null;
            }

            long unixSeconds = 0;
            if (root.TryGetProperty("t", out var tEl) && tEl.ValueKind == JsonValueKind.Number)
                unixSeconds = tEl.GetInt64();

            var asOf = unixSeconds > 0
                ? DateTimeOffset.FromUnixTimeSeconds(unixSeconds)
                : DateTimeOffset.UtcNow;

            return new PriceQuote(symbol, current, "USD", asOf);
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

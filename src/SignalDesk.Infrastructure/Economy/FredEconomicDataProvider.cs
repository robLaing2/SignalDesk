using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SignalDesk.Application.Ports;
using SignalDesk.Domain.Economy;

namespace SignalDesk.Infrastructure.Economy;

public sealed class FredEconomicDataProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<FredOptions> options,
    ILogger<FredEconomicDataProvider> logger) : IEconomicDataProvider
{
    private readonly FredOptions _options = options.Value;

    public async Task<IReadOnlyList<EconomicObservation>> GetObservationsAsync(
        string seriesId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var key = _options.ApiKey.Trim();
        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException("Fred:ApiKey is not configured.");

        var lim = Math.Clamp(limit, 1, 200);
        var sid = Uri.EscapeDataString(seriesId.Trim());
        var token = Uri.EscapeDataString(key);
        var url =
            $"series/observations?series_id={sid}&api_key={token}&file_type=json&sort_order=desc&limit={lim}";

        var client = httpClientFactory.CreateClient("Fred");
        using var response = await client
            .GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning(
                "FRED HTTP {Status} for {Series}: {Body}",
                (int)response.StatusCode,
                seriesId,
                body);
            return Array.Empty<EconomicObservation>();
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("observations", out var arr) ||
                arr.ValueKind != JsonValueKind.Array)
                return Array.Empty<EconomicObservation>();

            var list = new List<EconomicObservation>(lim);
            foreach (var el in arr.EnumerateArray())
            {
                if (list.Count >= lim)
                    break;

                if (!el.TryGetProperty("date", out var dateEl))
                    continue;

                var dateStr = dateEl.GetString();
                if (string.IsNullOrEmpty(dateStr) || !DateOnly.TryParse(dateStr, out var date))
                    continue;

                if (!el.TryGetProperty("value", out var valEl))
                    continue;

                var raw = valEl.GetString();
                if (string.IsNullOrEmpty(raw) || raw == ".")
                    continue;

                if (!decimal.TryParse(raw, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out var value))
                    continue;

                list.Add(new EconomicObservation(date, value));
            }

            return list;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "FRED response parse failed for {Series}", seriesId);
            return Array.Empty<EconomicObservation>();
        }
    }
}

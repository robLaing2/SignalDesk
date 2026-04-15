using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SignalDesk.Application.Ports;
using SignalDesk.Core.Economy;
using SignalDesk.Infrastructure.Economy.Models;

namespace SignalDesk.Infrastructure.Economy;

/// <summary>
/// Calls FRED via HttpClient with an explicit query string so <c>api_key</c> is always sent.
/// Refit was observed to omit <c>api_key</c> in some cases, which makes FRED return
/// "Variable api_key is not set" (HTTP 400).
/// </summary>
public sealed class FredEconomicDataProvider(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    IOptions<FredOptions> options,
    ILogger<FredEconomicDataProvider> logger) : IEconomicDataProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public async Task<IReadOnlyList<EconomicObservation>> GetObservationsAsync(
        string seriesId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var rawKey = configuration[$"{FredOptions.SectionName}:ApiKey"] ?? options.Value.ApiKey;
        var key = NormalizeFredApiKey(rawKey);
        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException("Fred:ApiKey is not configured.");

        var lim = Math.Clamp(limit, 1, 200);

        try
        {
            var client = httpClientFactory.CreateClient("Fred");
            var path = BuildObservationsPath(seriesId.Trim(), key, lim);
            using var httpResponse = await client
                .GetAsync(path, cancellationToken)
                .ConfigureAwait(false);

            var body = await httpResponse.Content
                .ReadAsStringAsync(cancellationToken)
                .ConfigureAwait(false);

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "FRED HTTP {Status} for {Series}: {Body}",
                    httpResponse.StatusCode,
                    seriesId,
                    body);
                return Array.Empty<EconomicObservation>();
            }

            FredObservationsResponse? response;
            try
            {
                response = JsonSerializer.Deserialize<FredObservationsResponse>(body, JsonOptions);
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "FRED JSON parse failed for {Series}", seriesId);
                return Array.Empty<EconomicObservation>();
            }

            if (response?.Observations == null)
                return Array.Empty<EconomicObservation>();

            var list = new List<EconomicObservation>(lim);
            foreach (var obs in response.Observations)
            {
                if (list.Count >= lim)
                    break;

                if (string.IsNullOrEmpty(obs.Date) || !DateOnly.TryParse(obs.Date, out var date))
                    continue;

                if (!TryParseFredValue(obs.Value, out var value))
                    continue;

                list.Add(new EconomicObservation(date, value));
            }

            return list;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "FRED request failed for {Series}", seriesId);
            return Array.Empty<EconomicObservation>();
        }
    }

    private static string BuildObservationsPath(string seriesId, string apiKey, int limit)
    {
        var lim = limit.ToString(CultureInfo.InvariantCulture);
        return
            $"series/observations?series_id={Uri.EscapeDataString(seriesId)}&api_key={Uri.EscapeDataString(apiKey)}&limit={lim}&file_type=json&sort_order=desc";
    }

    private static string NormalizeFredApiKey(string? apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            return "";

        return apiKey.Trim().ToLowerInvariant();
    }

    private static bool TryParseFredValue(JsonElement el, out decimal value)
    {
        value = default;
        if (el.ValueKind == JsonValueKind.String)
        {
            var s = el.GetString();
            if (string.IsNullOrEmpty(s) || s == ".")
                return false;
            return decimal.TryParse(
                s,
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out value);
        }

        if (el.ValueKind == JsonValueKind.Number)
        {
            value = el.GetDecimal();
            return true;
        }

        return false;
    }
}

using System.Text.Json;

namespace SignalDesk.Application.Widgets;

internal static class EconomicWidgetConfiguration
{
    private const int DefaultLimit = 24;
    private const int MaxLimit = 200;

    public static (IReadOnlyList<string> SeriesIds, int Limit) Parse(string configurationJson) =>
        ParseInternal(configurationJson);

    public static void Validate(string configurationJson)
    {
        var (ids, limit) = ParseInternal(configurationJson);
        if (ids.Count == 0)
        {
            throw new InvalidOperationException(
                "Economic series widget configuration must include at least one id in \"seriesIds\".");
        }

        if (limit < 1 || limit > MaxLimit)
        {
            throw new InvalidOperationException(
                $"Economic series \"limit\" must be between 1 and {MaxLimit}.");
        }
    }

    private static (List<string> SeriesIds, int Limit) ParseInternal(string configurationJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(configurationJson);
            if (!doc.RootElement.TryGetProperty("seriesIds", out var arr) || arr.ValueKind != JsonValueKind.Array)
                return ([], DefaultLimit);

            var ids = arr.EnumerateArray()
                .Select(e => e.GetString())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!.Trim().ToUpperInvariant())
                .Distinct(StringComparer.Ordinal)
                .ToList();

            var limit = DefaultLimit;
            if (doc.RootElement.TryGetProperty("limit", out var limEl) && limEl.ValueKind == JsonValueKind.Number)
                limit = limEl.GetInt32();

            return (ids, limit);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "Economic series configuration must be valid JSON with a \"seriesIds\" array.",
                ex);
        }
    }
}

using System.Text.Json;

namespace SignalDesk.Application.Widgets;

internal static class EconomicWidgetConfiguration
{
    private const int DefaultLimit = 24;
    private const int MaxLimit = 200;

    public static (string SeriesId, int Limit) Parse(string configurationJson) =>
        ParseInternal(configurationJson);

    public static void Validate(string configurationJson)
    {
        var (id, limit) = ParseInternal(configurationJson);
        if (string.IsNullOrEmpty(id))
        {
            throw new InvalidOperationException(
                "Economic series widget configuration must include a non-empty \"seriesId\".");
        }

        if (limit < 1 || limit > MaxLimit)
        {
            throw new InvalidOperationException(
                $"Economic series \"limit\" must be between 1 and {MaxLimit}.");
        }
    }

    private static (string SeriesId, int Limit) ParseInternal(string configurationJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(configurationJson);
            string? id = null;
            if (doc.RootElement.TryGetProperty("seriesId", out var sid) &&
                sid.ValueKind == JsonValueKind.String)
                id = sid.GetString()?.Trim();

            var limit = DefaultLimit;
            if (doc.RootElement.TryGetProperty("limit", out var limEl) && limEl.ValueKind == JsonValueKind.Number)
                limit = limEl.GetInt32();

            return (string.IsNullOrEmpty(id) ? "" : id.ToUpperInvariant(), limit);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "Economic series configuration must be valid JSON with a \"seriesId\" string.",
                ex);
        }
    }
}

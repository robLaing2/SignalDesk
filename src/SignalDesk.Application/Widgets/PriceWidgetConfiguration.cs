using System.Text.Json;

namespace SignalDesk.Application.Widgets;

internal static class PriceWidgetConfiguration
{
    public static IReadOnlyList<string> ParseSymbols(string configurationJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(configurationJson);
            if (!doc.RootElement.TryGetProperty("symbols", out var arr) || arr.ValueKind != JsonValueKind.Array)
                return [];

            return arr.EnumerateArray()
                .Select(e => e.GetString())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "Price widget configuration must be valid JSON with a \"symbols\" array.",
                ex);
        }
    }

    public static void Validate(string configurationJson)
    {
        var symbols = ParseSymbols(configurationJson);
        if (symbols.Count == 0)
        {
            throw new InvalidOperationException(
                "Price widget configuration must include at least one symbol in \"symbols\".");
        }
    }
}

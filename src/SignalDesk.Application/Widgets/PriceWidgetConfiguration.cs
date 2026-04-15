using System.Text.Json;

namespace SignalDesk.Application.Widgets;

internal static class PriceWidgetConfiguration
{
    public static string ParseSymbol(string configurationJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(configurationJson);
            if (doc.RootElement.TryGetProperty("symbol", out var sym) &&
                sym.ValueKind == JsonValueKind.String)
            {
                var s = sym.GetString()?.Trim();
                if (!string.IsNullOrEmpty(s))
                    return s.ToUpperInvariant();
            }
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "Price widget configuration must be valid JSON with a \"symbol\" string.",
                ex);
        }

        return "";
    }

    public static void Validate(string configurationJson)
    {
        var symbol = ParseSymbol(configurationJson);
        if (string.IsNullOrEmpty(symbol))
        {
            throw new InvalidOperationException(
                "Price widget configuration must include a non-empty \"symbol\".");
        }
    }
}

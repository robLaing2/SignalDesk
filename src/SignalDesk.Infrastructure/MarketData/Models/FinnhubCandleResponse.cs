using System.Text.Json.Serialization;

namespace SignalDesk.Infrastructure.MarketData.Models;

public sealed record FinnhubCandleResponse(
    [property: JsonPropertyName("c")] decimal[]? Close,
    [property: JsonPropertyName("t")] long[]? Timestamp,
    [property: JsonPropertyName("s")] string? Status,
    [property: JsonPropertyName("error")] string? Error);

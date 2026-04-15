using System.Text.Json.Serialization;

namespace SignalDesk.Infrastructure.MarketData.Models;

public sealed record FinnhubQuoteResponse(
    [property: JsonPropertyName("c")] decimal CurrentPrice,
    [property: JsonPropertyName("pc")] decimal PreviousClose,
    [property: JsonPropertyName("t")] long Timestamp,
    [property: JsonPropertyName("error")] string? Error);

using System.Text.Json;
using System.Text.Json.Serialization;

namespace SignalDesk.Infrastructure.Economy.Models;

public sealed record FredObservationsResponse(
    [property: JsonPropertyName("observations")] List<FredObservation>? Observations);

public sealed record FredObservation(
    [property: JsonPropertyName("date")] string Date,
    [property: JsonPropertyName("value")] JsonElement Value);

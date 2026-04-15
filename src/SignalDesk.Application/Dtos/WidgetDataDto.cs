namespace SignalDesk.Application.Dtos;

/// <summary>Payload for <c>GET /api/widgets/{id}/data</c>; <see cref="Kind"/> is <c>price</c> or <c>economic</c>.</summary>
public sealed record WidgetDataDto(
    string Kind,
    IReadOnlyList<PriceQuoteDto>? Quotes,
    IReadOnlyList<EconomicSeriesDto>? Series,
    IReadOnlyList<PriceHistoryPointDto>? PriceHistory);

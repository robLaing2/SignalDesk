namespace SignalDesk.Application.Dtos;

public sealed record PriceQuoteDto(
    string Symbol,
    decimal LastPrice,
    string Currency,
    DateTimeOffset AsOf,
    decimal? PreviousClose);

namespace SignalDesk.Core.Market;

public sealed record PriceQuote(
    string Symbol,
    decimal LastPrice,
    string Currency,
    DateTimeOffset AsOf,
    decimal? PreviousClose = null);

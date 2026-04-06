namespace SignalDesk.Domain.Market;

public sealed record PriceQuote(
    string Symbol,
    decimal LastPrice,
    string Currency,
    DateTimeOffset AsOf);

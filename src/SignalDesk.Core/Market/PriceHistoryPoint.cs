namespace SignalDesk.Core.Market;

public sealed record PriceHistoryPoint(DateTimeOffset AsOf, decimal Close);

namespace SignalDesk.Application.Dtos;

public sealed record PriceHistoryPointDto(DateTimeOffset AsOf, decimal Close);

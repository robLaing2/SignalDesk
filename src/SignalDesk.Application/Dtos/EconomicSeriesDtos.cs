namespace SignalDesk.Application.Dtos;

public sealed record EconomicObservationDto(DateOnly Date, decimal Value);

public sealed record EconomicSeriesDto(string SeriesId, IReadOnlyList<EconomicObservationDto> Observations);

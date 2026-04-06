using SignalDesk.Domain.Economy;

namespace SignalDesk.Application.Ports;

public interface IEconomicDataProvider
{
    /// <summary>Most recent observations first (newest date first).</summary>
    Task<IReadOnlyList<EconomicObservation>> GetObservationsAsync(
        string seriesId,
        int limit,
        CancellationToken cancellationToken = default);
}

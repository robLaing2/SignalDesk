using SignalDesk.Application.Ports;
using SignalDesk.Domain.Economy;

namespace SignalDesk.Infrastructure.Economy;

public sealed class FakeEconomicDataProvider : IEconomicDataProvider
{
    public Task<IReadOnlyList<EconomicObservation>> GetObservationsAsync(
        string seriesId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var n = Math.Clamp(limit, 1, 200);
        var id = seriesId.Trim().ToUpperInvariant();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var list = new List<EconomicObservation>(n);
        for (var i = 0; i < n; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var d = today.AddMonths(-i);
            var h = HashCode.Combine(id, d.Year, d.Month);
            var value = (Math.Abs(h) % 10_000) / 100m + 1m;
            list.Add(new EconomicObservation(d, value));
        }

        return Task.FromResult<IReadOnlyList<EconomicObservation>>(list);
    }
}

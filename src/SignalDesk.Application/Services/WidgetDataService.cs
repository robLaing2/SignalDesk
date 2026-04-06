using SignalDesk.Application.Dtos;
using SignalDesk.Application.Ports;
using SignalDesk.Application.Widgets;
using SignalDesk.Domain.Widgets;

namespace SignalDesk.Application.Services;

public sealed class WidgetDataService
{
    private readonly IWidgetStore _store;
    private readonly IMarketDataProvider _market;
    private readonly IEconomicDataProvider _economic;

    public WidgetDataService(
        IWidgetStore store,
        IMarketDataProvider market,
        IEconomicDataProvider economic)
    {
        _store = store;
        _market = market;
        _economic = economic;
    }

    public async Task<WidgetDataDto?> GetWidgetDataAsync(
        Guid widgetId,
        CancellationToken cancellationToken = default)
    {
        var widget = _store.GetById(WidgetId.From(widgetId));
        if (widget is null)
            return null;

        return widget.Type switch
        {
            WidgetType.Price => await GetPriceDataInternalAsync(widget, cancellationToken).ConfigureAwait(false),
            WidgetType.EconomicSeries => await GetEconomicDataInternalAsync(widget, cancellationToken)
                .ConfigureAwait(false),
            _ => null,
        };
    }

    private async Task<WidgetDataDto?> GetPriceDataInternalAsync(
        Widget widget,
        CancellationToken cancellationToken)
    {
        var symbols = PriceWidgetConfiguration.ParseSymbols(widget.ConfigurationJson);
        if (symbols.Count == 0)
        {
            throw new InvalidOperationException(
                "Price widget configuration must include at least one symbol in \"symbols\".");
        }

        var quotes = await _market.GetQuotesAsync(symbols, cancellationToken).ConfigureAwait(false);
        var dtos = quotes
            .Select(q => new PriceQuoteDto(q.Symbol, q.LastPrice, q.Currency, q.AsOf))
            .ToList();

        return new WidgetDataDto("price", dtos, null);
    }

    private async Task<WidgetDataDto?> GetEconomicDataInternalAsync(
        Widget widget,
        CancellationToken cancellationToken)
    {
        var (seriesIds, limit) = EconomicWidgetConfiguration.Parse(widget.ConfigurationJson);
        if (seriesIds.Count == 0)
        {
            throw new InvalidOperationException(
                "Economic series widget configuration must include at least one id in \"seriesIds\".");
        }

        var seriesList = new List<EconomicSeriesDto>(seriesIds.Count);
        foreach (var id in seriesIds)
        {
            var observations = await _economic
                .GetObservationsAsync(id, limit, cancellationToken)
                .ConfigureAwait(false);
            var dtos = observations
                .Select(o => new EconomicObservationDto(o.Date, o.Value))
                .ToList();
            seriesList.Add(new EconomicSeriesDto(id, dtos));
        }

        return new WidgetDataDto("economic", null, seriesList);
    }
}

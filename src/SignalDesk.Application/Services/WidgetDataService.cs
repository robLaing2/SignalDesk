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
        var symbol = PriceWidgetConfiguration.ParseSymbol(widget.ConfigurationJson);
        if (string.IsNullOrEmpty(symbol))
        {
            throw new InvalidOperationException(
                "Price widget configuration must include a non-empty \"symbol\".");
        }

        var quotes = await _market
            .GetQuotesAsync([symbol], cancellationToken)
            .ConfigureAwait(false);
        var dtos = quotes
            .Select(q => new PriceQuoteDto(q.Symbol, q.LastPrice, q.Currency, q.AsOf))
            .ToList();

        return new WidgetDataDto("price", dtos, null);
    }

    private async Task<WidgetDataDto?> GetEconomicDataInternalAsync(
        Widget widget,
        CancellationToken cancellationToken)
    {
        var (seriesId, limit) = EconomicWidgetConfiguration.Parse(widget.ConfigurationJson);
        if (string.IsNullOrEmpty(seriesId))
        {
            throw new InvalidOperationException(
                "Economic series widget configuration must include a non-empty \"seriesId\".");
        }

        var observations = await _economic
            .GetObservationsAsync(seriesId, limit, cancellationToken)
            .ConfigureAwait(false);
        var dtos = observations
            .Select(o => new EconomicObservationDto(o.Date, o.Value))
            .ToList();
        var seriesList = new List<EconomicSeriesDto> { new(seriesId, dtos) };

        return new WidgetDataDto("economic", null, seriesList);
    }
}

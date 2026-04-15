using SignalDesk.Application.Dtos;
using SignalDesk.Application.Ports;
using SignalDesk.Application.Widgets;
using SignalDesk.Core.Widgets;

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
            .Select(q => new PriceQuoteDto(q.Symbol, q.LastPrice, q.Currency, q.AsOf, q.PreviousClose))
            .ToList();

        var history = await _market
            .GetPriceHistoryAsync(symbol, cancellationToken)
            .ConfigureAwait(false);
        var historyDtos = history
            .Select(h => new PriceHistoryPointDto(h.AsOf, h.Close))
            .ToList();

        // Finnhub /stock/candle is premium; free keys get HTTP 403 — interpolate from quote instead.
        if (historyDtos.Count < 2 && dtos.Count > 0)
            historyDtos = BuildSparklineFallbackFromQuote(dtos[0]).ToList();

        return new WidgetDataDto("price", dtos, null, historyDtos);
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

        return new WidgetDataDto("economic", null, seriesList, null);
    }

    /// <summary>
    /// When historical candles are unavailable (e.g. Finnhub free tier), build a simple trend line
    /// from previous close to last so the UI can still render a sparkline.
    /// </summary>
    private static IReadOnlyList<PriceHistoryPointDto> BuildSparklineFallbackFromQuote(PriceQuoteDto q)
    {
        const int n = 32;
        var last = q.LastPrice;
        var prev = q.PreviousClose ?? last;
        if (prev == last)
            prev = last * 0.999m;

        var end = q.AsOf;
        var list = new List<PriceHistoryPointDto>(n);
        for (var i = 0; i < n; i++)
        {
            var frac = n <= 1 ? 1m : i / (decimal)(n - 1);
            var price = prev + (last - prev) * frac;
            var asOf = end.AddDays(-(n - 1 - i));
            list.Add(new PriceHistoryPointDto(asOf, price));
        }

        return list;
    }
}

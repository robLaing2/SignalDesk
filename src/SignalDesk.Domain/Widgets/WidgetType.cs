namespace SignalDesk.Domain.Widgets;

public enum WidgetType
{
    Price,

    /// <summary>FRED-style macro time series (see widget configuration JSON).</summary>
    EconomicSeries,
}

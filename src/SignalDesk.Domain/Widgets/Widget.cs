namespace SignalDesk.Domain.Widgets;

/// <summary>
/// Dashboard tile: type selects how <see cref="ConfigurationJson"/> is interpreted (Application layer).
/// One equity symbol or one FRED series per widget.
/// </summary>
public sealed record Widget(
    WidgetId Id,
    WidgetType Type,
    string ConfigurationJson,
    int SortOrder = 0);

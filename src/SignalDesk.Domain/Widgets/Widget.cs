namespace SignalDesk.Domain.Widgets;

/// <summary>
/// Dashboard tile: type selects how <see cref="ConfigurationJson"/> is interpreted (Application layer).
/// </summary>
public sealed record Widget(
    WidgetId Id,
    WidgetType Type,
    string Title,
    string ConfigurationJson,
    int SortOrder = 0);

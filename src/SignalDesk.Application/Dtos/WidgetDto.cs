using SignalDesk.Core.Widgets;

namespace SignalDesk.Application.Dtos;

public sealed record WidgetDto(
    Guid Id,
    WidgetType Type,
    string ConfigurationJson,
    int SortOrder);

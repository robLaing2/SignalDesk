using SignalDesk.Domain.Widgets;

namespace SignalDesk.Application.Dtos;

public sealed record WidgetDto(
    Guid Id,
    WidgetType Type,
    string ConfigurationJson,
    int SortOrder);

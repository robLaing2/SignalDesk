using SignalDesk.Domain.Widgets;

namespace SignalDesk.Application.Dtos;

public sealed record WidgetDto(
    Guid Id,
    WidgetType Type,
    string Title,
    string ConfigurationJson,
    int SortOrder);

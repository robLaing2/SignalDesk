using SignalDesk.Application.Dtos;
using SignalDesk.Application.Ports;
using SignalDesk.Application.Widgets;
using SignalDesk.Domain.Widgets;

namespace SignalDesk.Application.Services;

public sealed class DashboardService
{
    private readonly IWidgetStore _store;

    public DashboardService(IWidgetStore store) => _store = store;

    public IReadOnlyList<WidgetDto> GetWidgets() =>
        _store.GetAll().Select(ToDto).ToList();

    public WidgetDto AddWidget(WidgetType type, string title, string configurationJson, int sortOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title is required.", nameof(title));

        ArgumentNullException.ThrowIfNull(configurationJson);

        ValidateConfiguration(type, configurationJson);

        var widget = new Widget(WidgetId.New(), type, title.Trim(), configurationJson, sortOrder);
        _store.Add(widget);
        return ToDto(widget);
    }

    public bool RemoveWidget(Guid id) => _store.Remove(WidgetId.From(id));

    public bool UpdateWidget(Guid id, WidgetType type, string title, string configurationJson, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title is required.", nameof(title));

        ArgumentNullException.ThrowIfNull(configurationJson);

        ValidateConfiguration(type, configurationJson);

        var wid = WidgetId.From(id);
        if (_store.GetById(wid) is null)
            return false;

        var updated = new Widget(wid, type, title.Trim(), configurationJson, sortOrder);
        return _store.Update(updated);
    }

    private static void ValidateConfiguration(WidgetType type, string configurationJson)
    {
        switch (type)
        {
            case WidgetType.Price:
                PriceWidgetConfiguration.Validate(configurationJson);
                break;
            case WidgetType.EconomicSeries:
                EconomicWidgetConfiguration.Validate(configurationJson);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported widget type.");
        }
    }

    private static WidgetDto ToDto(Widget w) =>
        new(w.Id.Value, w.Type, w.Title, w.ConfigurationJson, w.SortOrder);
}

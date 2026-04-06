using SignalDesk.Domain.Widgets;

namespace SignalDesk.Application.Ports;

public interface IWidgetStore
{
    IReadOnlyList<Widget> GetAll();

    Widget? GetById(WidgetId id);

    void Add(Widget widget);

    bool Remove(WidgetId id);

    bool Update(Widget widget);
}

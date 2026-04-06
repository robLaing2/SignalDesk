using System.Collections.Concurrent;
using SignalDesk.Application.Ports;
using SignalDesk.Domain.Widgets;

namespace SignalDesk.Infrastructure.Persistence;

public sealed class InMemoryWidgetStore : IWidgetStore
{
    private readonly ConcurrentDictionary<Guid, Widget> _items = new();

    public IReadOnlyList<Widget> GetAll() =>
        _items.Values
            .OrderBy(w => w.SortOrder)
            .ThenBy(w => w.Id.Value)
            .ToList();

    public Widget? GetById(WidgetId id) =>
        _items.TryGetValue(id.Value, out var w) ? w : null;

    public void Add(Widget widget)
    {
        if (!_items.TryAdd(widget.Id.Value, widget))
            throw new InvalidOperationException($"Widget {widget.Id} already exists.");
    }

    public bool Remove(WidgetId id) => _items.TryRemove(id.Value, out _);

    public bool Update(Widget widget)
    {
        if (!_items.ContainsKey(widget.Id.Value))
            return false;

        _items[widget.Id.Value] = widget;
        return true;
    }
}

namespace SignalDesk.Domain.Widgets;

public readonly record struct WidgetId(Guid Value)
{
    public static WidgetId New() => new(Guid.NewGuid());

    public static WidgetId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}

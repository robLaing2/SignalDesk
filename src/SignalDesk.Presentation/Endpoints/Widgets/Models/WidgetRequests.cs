using SignalDesk.Core.Widgets;

namespace SignalDesk.Presentation.Endpoints.Widgets.Models;

public sealed class AddWidgetRequest
{
    public WidgetType Type { get; set; }

    public string ConfigurationJson { get; set; } = "";

    public int SortOrder { get; set; }
}

public sealed class UpdateWidgetRequest
{
    public Guid Id { get; set; }

    public WidgetType Type { get; set; }

    public string ConfigurationJson { get; set; } = "";

    public int SortOrder { get; set; }
}

public sealed class DeleteWidgetRequest
{
    public Guid Id { get; set; }
}

public sealed class GetWidgetDataRequest
{
    public Guid Id { get; set; }
}

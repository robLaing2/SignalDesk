using FastEndpoints;
using SignalDesk.Application.Dtos;
using SignalDesk.Application.Services;

namespace SignalDesk.Presentation.Endpoints.Widgets;

public sealed class ListWidgetsEndpoint(DashboardService dashboard) : EndpointWithoutRequest<List<WidgetDto>>
{
    public override void Configure()
    {
        Get("/api/widgets");
        Tags("Widgets");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var list = dashboard.GetWidgets().ToList();
        await Send.OkAsync(list, ct);
    }
}

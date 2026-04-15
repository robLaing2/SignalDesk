using FastEndpoints;
using SignalDesk.Application.Services;
using SignalDesk.Presentation.Endpoints.Widgets.Models;

namespace SignalDesk.Presentation.Endpoints.Widgets;

public sealed class DeleteWidgetEndpoint(DashboardService dashboard) : Endpoint<DeleteWidgetRequest>
{
    public override void Configure()
    {
        Delete("/api/widgets/{id}");
        Tags("Widgets");
    }

    public override async Task HandleAsync(DeleteWidgetRequest req, CancellationToken ct)
    {
        if (!dashboard.RemoveWidget(req.Id))
            await Send.NotFoundAsync(ct);
        else
            await Send.NoContentAsync(ct);
    }
}

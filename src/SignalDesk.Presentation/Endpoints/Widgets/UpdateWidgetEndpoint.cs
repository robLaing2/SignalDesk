using FastEndpoints;
using Microsoft.AspNetCore.Http;
using SignalDesk.Application.Services;
using SignalDesk.Presentation.Endpoints.Widgets.Models;

namespace SignalDesk.Presentation.Endpoints.Widgets;

public sealed class UpdateWidgetEndpoint(DashboardService dashboard) : Endpoint<UpdateWidgetRequest>
{
    public override void Configure()
    {
        Put("/api/widgets/{id}");
        Tags("Widgets");
    }

    public override async Task HandleAsync(UpdateWidgetRequest req, CancellationToken ct)
    {
        try
        {
            var ok = dashboard.UpdateWidget(req.Id, req.Type, req.ConfigurationJson, req.SortOrder);
            if (!ok)
                await Send.NotFoundAsync(ct);
            else
                await Send.NoContentAsync(ct);
        }
        catch (ArgumentException ex)
        {
            await Send.ResultAsync(Results.BadRequest(new { error = ex.Message }));
        }
        catch (InvalidOperationException ex)
        {
            await Send.ResultAsync(Results.BadRequest(new { error = ex.Message }));
        }
    }
}

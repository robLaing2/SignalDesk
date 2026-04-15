using FastEndpoints;
using Microsoft.AspNetCore.Http;
using SignalDesk.Application.Dtos;
using SignalDesk.Application.Services;
using SignalDesk.Presentation.Endpoints.Widgets.Models;

namespace SignalDesk.Presentation.Endpoints.Widgets;

public sealed class CreateWidgetEndpoint(DashboardService dashboard) : Endpoint<AddWidgetRequest, WidgetDto>
{
    public override void Configure()
    {
        Post("/api/widgets");
        Tags("Widgets");
    }

    public override async Task HandleAsync(AddWidgetRequest req, CancellationToken ct)
    {
        try
        {
            var dto = dashboard.AddWidget(req.Type, req.ConfigurationJson, req.SortOrder);
            HttpContext.Response.Headers.Location = $"/api/widgets/{dto.Id}";
            await Send.ResponseAsync(dto, StatusCodes.Status201Created, ct);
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

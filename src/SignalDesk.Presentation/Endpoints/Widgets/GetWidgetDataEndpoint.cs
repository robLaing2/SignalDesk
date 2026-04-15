using FastEndpoints;
using Microsoft.AspNetCore.Http;
using SignalDesk.Application.Dtos;
using SignalDesk.Application.Services;
using SignalDesk.Presentation.Endpoints.Widgets.Models;

namespace SignalDesk.Presentation.Endpoints.Widgets;

public sealed class GetWidgetDataEndpoint(WidgetDataService widgetData) : Endpoint<GetWidgetDataRequest, WidgetDataDto>
{
    public override void Configure()
    {
        Get("/api/widgets/{id}/data");
        Tags("Widgets");
    }

    public override async Task HandleAsync(GetWidgetDataRequest req, CancellationToken ct)
    {
        try
        {
            var result = await widgetData.GetWidgetDataAsync(req.Id, ct).ConfigureAwait(false);
            if (result is null)
                await Send.NotFoundAsync(ct);
            else
                await Send.OkAsync(result, ct);
        }
        catch (InvalidOperationException ex)
        {
            await Send.ResultAsync(Results.BadRequest(new { error = ex.Message }));
        }
    }
}

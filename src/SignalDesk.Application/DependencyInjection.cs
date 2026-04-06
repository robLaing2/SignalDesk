using Microsoft.Extensions.DependencyInjection;
using SignalDesk.Application.Services;

namespace SignalDesk.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<DashboardService>();
        services.AddScoped<WidgetDataService>();
        return services;
    }
}

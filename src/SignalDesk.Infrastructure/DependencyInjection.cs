using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Refit;
using SignalDesk.Application.Ports;
using SignalDesk.Infrastructure.Economy;
using SignalDesk.Infrastructure.MarketData;
using SignalDesk.Infrastructure.Persistence;

namespace SignalDesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<FinnhubOptions>(configuration.GetSection(FinnhubOptions.SectionName));
        services.Configure<FredOptions>(configuration.GetSection(FredOptions.SectionName));

        services.AddSingleton<IWidgetStore, InMemoryWidgetStore>();

        var apiKey = configuration[$"{FinnhubOptions.SectionName}:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            services.AddSingleton<IMarketDataProvider, FakeMarketDataProvider>();
        }
        else
        {
            services.AddRefitClient<IFinnhubApi>()
                .ConfigureHttpClient(c =>
                {
                    c.BaseAddress = new Uri("https://finnhub.io/api/v1/");
                    c.Timeout = TimeSpan.FromSeconds(30);
                });
            services.AddSingleton<IMarketDataProvider, FinnhubMarketDataProvider>();
        }

        var fredKey = configuration[$"{FredOptions.SectionName}:ApiKey"];
        if (string.IsNullOrWhiteSpace(fredKey))
        {
            services.AddSingleton<IEconomicDataProvider, FakeEconomicDataProvider>();
        }
        else
        {
            services.AddHttpClient("Fred", c =>
            {
                c.BaseAddress = new Uri("https://api.stlouisfed.org/fred/");
                c.Timeout = TimeSpan.FromSeconds(45);
            });
            services.AddSingleton<IEconomicDataProvider, FredEconomicDataProvider>();
        }

        return services;
    }
}

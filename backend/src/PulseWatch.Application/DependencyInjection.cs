using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Options;
using PulseWatch.Application.Services;

namespace PulseWatch.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration? configuration = null)
    {
        if (configuration is not null)
        {
            services.Configure<TelemetrySimulationOptions>(configuration.GetSection(TelemetrySimulationOptions.SectionName));
        }
        else
        {
            services.Configure<TelemetrySimulationOptions>(_ => { });
        }

        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<IEndpointService, EndpointService>();
        services.AddSingleton<ITelemetrySimulator, TelemetrySimulator>();
        services.AddScoped<ITelemetryIngestionService, TelemetryIngestionService>();
        services.AddScoped<ITelemetryCollectionService, TelemetryCollectionService>();
        return services;
    }
}

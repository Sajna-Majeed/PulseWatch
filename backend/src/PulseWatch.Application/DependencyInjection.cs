using Microsoft.Extensions.DependencyInjection;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Services;

namespace PulseWatch.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<IEndpointService, EndpointService>();
        return services;
    }
}

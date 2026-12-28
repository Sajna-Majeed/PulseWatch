using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Infrastructure.Health;
using PulseWatch.Infrastructure.Options;
using PulseWatch.Infrastructure.Persistence;
using PulseWatch.Infrastructure.Persistence.Repositories;

namespace PulseWatch.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DatabaseOptions>(options =>
        {
            options.PulseWatch = configuration.GetConnectionString("PulseWatch") ?? string.Empty;
        });

        services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();
        services.AddScoped<IDatabaseHealthProbe, SqlDatabaseHealthProbe>();
        services.AddScoped<IUnitOfWork, SqlUnitOfWork>();
        services.AddScoped<IMonitoredEndpointRepository, MonitoredEndpointRepository>();
        services.AddScoped<IMetricBucketRepository, MetricBucketRepository>();
        services.AddScoped<IModelRunRepository, ModelRunRepository>();
        services.AddScoped<IAnomalyEventRepository, AnomalyEventRepository>();
        services.AddScoped<IForecastResultRepository, ForecastResultRepository>();
        return services;
    }
}

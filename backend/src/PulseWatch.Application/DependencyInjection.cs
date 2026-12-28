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
            services.Configure<ResponseTimeAnomalyDetectionOptions>(configuration.GetSection(ResponseTimeAnomalyDetectionOptions.SectionName));
            services.Configure<TrafficForecastingOptions>(configuration.GetSection(TrafficForecastingOptions.SectionName));
            services.Configure<ModelManagementOptions>(configuration.GetSection(ModelManagementOptions.SectionName));
        }
        else
        {
            services.Configure<TelemetrySimulationOptions>(_ => { });
            services.Configure<ResponseTimeAnomalyDetectionOptions>(_ => { });
            services.Configure<TrafficForecastingOptions>(_ => { });
            services.Configure<ModelManagementOptions>(_ => { });
        }

        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<IEndpointService, EndpointService>();
        services.AddScoped<IMetricQueryService, MetricQueryService>();
        services.AddScoped<IAnomalyDetectionService, AnomalyDetectionService>();
        services.AddScoped<ITrafficForecastService, TrafficForecastService>();
        services.AddScoped<IModelManagementService, ModelManagementService>();
        services.AddScoped<IModelTrainingProcessor, ModelTrainingProcessor>();
        services.AddSingleton<ITelemetrySimulator, TelemetrySimulator>();
        services.AddScoped<ITelemetryIngestionService, TelemetryIngestionService>();
        services.AddScoped<ITelemetryCollectionService, TelemetryCollectionService>();
        return services;
    }
}

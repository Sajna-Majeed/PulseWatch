using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PulseWatch.Application.Abstractions;
using PulseWatch.ML.Detection;
using PulseWatch.ML.Forecasting;
using PulseWatch.ML.Options;

namespace PulseWatch.ML;

public static class DependencyInjection
{
    public static IServiceCollection AddMachineLearning(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ModelStorageOptions>(configuration.GetSection(ModelStorageOptions.SectionName));
        services.AddSingleton<IResponseTimeSpikeDetector, MlNetResponseTimeSpikeDetector>();
        services.AddSingleton<ITrafficForecaster, MlNetTrafficForecaster>();
        services.AddSingleton<IModelArtifactStore, FileModelArtifactStore>();
        return services;
    }
}

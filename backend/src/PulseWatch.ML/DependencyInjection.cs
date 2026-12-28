using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PulseWatch.ML.Options;

namespace PulseWatch.ML;

public static class DependencyInjection
{
    public static IServiceCollection AddMachineLearning(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ModelStorageOptions>(configuration.GetSection(ModelStorageOptions.SectionName));
        return services;
    }
}

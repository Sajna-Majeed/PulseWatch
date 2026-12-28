using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PulseWatch.Application.Abstractions;
using PulseWatch.Infrastructure.Health;
using PulseWatch.Infrastructure.Options;
using PulseWatch.Infrastructure.Persistence;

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
        return services;
    }
}

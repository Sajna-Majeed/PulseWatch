using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Infrastructure;

namespace PulseWatch.IntegrationTests.Persistence;

public sealed class PersistenceFixture : IAsyncLifetime
{
    public ServiceProvider Services { get; private set; } = null!;

    public Task InitializeAsync()
    {
        var settingsPath = ResolveSettingsPath();
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(settingsPath, optional: false)
            .AddJsonFile(Path.ChangeExtension(settingsPath, ".local.json"), optional: true)
            .AddJsonFile(ResolveLocalSettingsPath(), optional: true)
            .AddEnvironmentVariables()
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);
        Services = services.BuildServiceProvider();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await Services.DisposeAsync();
    }

    public T GetRequiredService<T>() where T : notnull => Services.GetRequiredService<T>();

    private static string ResolveSettingsPath()
    {
        var copied = Path.Combine(AppContext.BaseDirectory, "appsettings.Development.json");
        if (File.Exists(copied))
        {
            return copied;
        }

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "PulseWatch.API", "appsettings.Development.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Could not locate API development settings for persistence tests.");
    }

    private static string ResolveLocalSettingsPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "PulseWatch.API", "appsettings.Development.local.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return Path.Combine(AppContext.BaseDirectory, "appsettings.Development.local.json");
    }
}

using Microsoft.Extensions.Options;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Options;
using PulseWatch.Domain.Telemetry;

namespace PulseWatch.Worker;

public sealed class Worker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<TelemetrySimulationOptions> _options;
    private readonly ILogger<Worker> _logger;

    public Worker(
        IServiceScopeFactory scopeFactory,
        IOptions<TelemetrySimulationOptions> options,
        ILogger<Worker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = _options.Value;
        _logger.LogInformation(
            "PulseWatch telemetry worker started. Enabled={Enabled}, Seed={RandomSeed}, Scenario={Scenario}, CycleScenarios={CycleScenarios}",
            settings.Enabled,
            settings.RandomSeed,
            settings.Scenario,
            settings.CycleScenarios);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CollectOnceAsync(stoppingToken);
                await DelayUntilNextIntervalAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Telemetry collection failed. The worker will retry on the next interval.");
                await DelayUntilNextIntervalAsync(stoppingToken);
            }
        }

        _logger.LogInformation("PulseWatch telemetry worker stopped.");
    }

    private async Task CollectOnceAsync(CancellationToken stoppingToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var collector = scope.ServiceProvider.GetRequiredService<ITelemetryCollectionService>();
        await collector.CollectAsync(DateTime.UtcNow, stoppingToken);

        var endpoints = scope.ServiceProvider.GetRequiredService<PulseWatch.Application.Abstractions.Persistence.IMonitoredEndpointRepository>();
        var detection = scope.ServiceProvider.GetRequiredService<IAnomalyDetectionService>();
        foreach (var endpoint in await endpoints.ListActiveAsync(stoppingToken))
        {
            stoppingToken.ThrowIfCancellationRequested();
            try
            {
                await detection.DetectResponseTimeAsync(endpoint.Id, stoppingToken);
            }
            catch (PulseWatch.Application.Common.Exceptions.ValidationException ex)
            {
                _logger.LogInformation(
                    "Response-time detection skipped for endpoint {EndpointId}: {Reason}",
                    endpoint.Id,
                    string.Join(" ", ex.Errors));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Response-time detection skipped for endpoint {EndpointId}", endpoint.Id);
            }
        }
    }

    private async Task DelayUntilNextIntervalAsync(CancellationToken stoppingToken)
    {
        var intervalSeconds = Math.Max(1, _options.Value.IntervalSeconds);
        var utcNow = DateTime.UtcNow;
        TimeSpan delay;

        if (intervalSeconds == 60)
        {
            var nextMinute = MetricBucketRules.TruncateToMinute(utcNow).AddMinutes(1);
            delay = nextMinute - utcNow;
        }
        else
        {
            delay = TimeSpan.FromSeconds(intervalSeconds);
        }

        if (delay < TimeSpan.FromMilliseconds(250))
        {
            delay = TimeSpan.FromMilliseconds(250);
        }

        _logger.LogDebug("Waiting {Delay} before the next telemetry collection.", delay);
        await Task.Delay(delay, stoppingToken);
    }
}

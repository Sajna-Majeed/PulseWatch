using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Options;
using PulseWatch.Domain.Telemetry;

namespace PulseWatch.Application.Services;

public sealed class TelemetryCollectionService : ITelemetryCollectionService
{
    private readonly IMonitoredEndpointRepository _endpoints;
    private readonly IMetricBucketRepository _buckets;
    private readonly ITelemetrySimulator _simulator;
    private readonly ITelemetryIngestionService _ingestion;
    private readonly TelemetrySimulationOptions _options;
    private readonly ILogger<TelemetryCollectionService> _logger;

    public TelemetryCollectionService(
        IMonitoredEndpointRepository endpoints,
        IMetricBucketRepository buckets,
        ITelemetrySimulator simulator,
        ITelemetryIngestionService ingestion,
        IOptions<TelemetrySimulationOptions> options,
        ILogger<TelemetryCollectionService> logger)
    {
        _endpoints = endpoints;
        _buckets = buckets;
        _simulator = simulator;
        _ingestion = ingestion;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<int> CollectAsync(DateTime utcNow, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            _logger.LogDebug("Telemetry simulation is disabled.");
            return 0;
        }

        var currentBucket = MetricBucketRules.TruncateToMinute(utcNow);
        var endpoints = await _endpoints.ListActiveAsync(cancellationToken);
        var inserted = 0;

        foreach (var endpoint in endpoints)
        {
            cancellationToken.ThrowIfCancellationRequested();
            inserted += await CollectEndpointAsync(endpoint.Id, currentBucket, cancellationToken);
        }

        _logger.LogInformation(
            "Telemetry collection completed for {EndpointCount} active endpoints at {BucketTimeUtc}. Inserted {InsertedCount} buckets.",
            endpoints.Count,
            currentBucket,
            inserted);

        return inserted;
    }

    private async Task<int> CollectEndpointAsync(Guid endpointId, DateTime currentBucket, CancellationToken cancellationToken)
    {
        var latest = await _buckets.GetLatestBucketTimeAsync(endpointId, cancellationToken);
        var start = latest is null
            ? currentBucket
            : latest.Value.AddMinutes(1);

        var maxCatchUp = Math.Max(0, _options.MaxCatchUpMinutes);
        var earliestAllowed = currentBucket.AddMinutes(-maxCatchUp);
        if (start < earliestAllowed)
        {
            start = earliestAllowed;
        }

        if (start > currentBucket)
        {
            return 0;
        }

        var inserted = 0;
        for (var bucketTime = start; bucketTime <= currentBucket; bucketTime = bucketTime.AddMinutes(1))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var observation = _simulator.Generate(endpointId, bucketTime);
            if (await _ingestion.IngestAsync(observation, cancellationToken))
            {
                inserted++;
            }
        }

        return inserted;
    }
}

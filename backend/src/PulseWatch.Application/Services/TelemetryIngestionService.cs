using Microsoft.Extensions.Logging;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Telemetry;
using PulseWatch.Domain.Entities;
using PulseWatch.Domain.Telemetry;

namespace PulseWatch.Application.Services;

public sealed class TelemetryIngestionService : ITelemetryIngestionService
{
    private readonly IMonitoredEndpointRepository _endpoints;
    private readonly IMetricBucketRepository _buckets;
    private readonly ILogger<TelemetryIngestionService> _logger;

    public TelemetryIngestionService(
        IMonitoredEndpointRepository endpoints,
        IMetricBucketRepository buckets,
        ILogger<TelemetryIngestionService> logger)
    {
        _endpoints = endpoints;
        _buckets = buckets;
        _logger = logger;
    }

    public async Task<bool> IngestAsync(TelemetryObservation observation, CancellationToken cancellationToken = default)
    {
        var endpoint = await _endpoints.GetByIdAsync(observation.EndpointId, cancellationToken);
        if (endpoint is null)
        {
            throw new NotFoundException("The endpoint was not found.");
        }

        var bucket = new MetricBucket
        {
            EndpointId = observation.EndpointId,
            BucketTime = MetricBucketRules.TruncateToMinute(observation.TimestampUtc),
            RequestCount = observation.RequestCount,
            SuccessCount = observation.SuccessCount,
            ErrorCount = observation.ErrorCount,
            AvgResponseMs = observation.AverageResponseTimeMs,
            MaxResponseMs = observation.MaximumResponseTimeMs,
            P95ResponseMs = observation.P95ResponseTimeMs,
            Http5xxCount = observation.Http5xxCount,
            CreatedAt = DateTime.UtcNow
        };

        var errors = MetricBucketRules.Validate(bucket);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        var inserted = await _buckets.InsertIfMissingAsync(bucket, cancellationToken);
        if (!inserted)
        {
            _logger.LogDebug(
                "Skipped duplicate metric bucket for endpoint {EndpointId} at {BucketTimeUtc}",
                bucket.EndpointId,
                bucket.BucketTime);
        }

        return inserted;
    }
}

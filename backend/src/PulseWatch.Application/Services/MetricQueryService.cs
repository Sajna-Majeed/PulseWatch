using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Metrics;

namespace PulseWatch.Application.Services;

public sealed class MetricQueryService : IMetricQueryService
{
    private const int DefaultLookbackMinutes = 360;
    private const int MaxRangeDays = 7;
    private readonly IMetricBucketRepository _buckets;
    private readonly IMonitoredEndpointRepository _endpoints;
    private readonly IAnomalyEventRepository _anomalies;

    public MetricQueryService(
        IMetricBucketRepository buckets,
        IMonitoredEndpointRepository endpoints,
        IAnomalyEventRepository anomalies)
    {
        _buckets = buckets;
        _endpoints = endpoints;
        _anomalies = anomalies;
    }

    public async Task<MetricSummaryDto> GetSummaryAsync(MetricQuery query, CancellationToken cancellationToken = default)
    {
        var (fromUtc, toUtc) = ResolveRange(query);
        await EnsureEndpointExistsAsync(query.EndpointId, cancellationToken);

        var (totalEndpoints, activeEndpoints) = await _endpoints.CountAsync(cancellationToken);
        var aggregate = await _buckets.GetAggregateAsync(query.EndpointId, fromUtc, toUtc, cancellationToken);
        var anomalyCount = await _anomalies.CountAsync(query.EndpointId, fromUtc, toUtc, cancellationToken);

        return new MetricSummaryDto
        {
            TotalEndpoints = totalEndpoints,
            ActiveEndpoints = activeEndpoints,
            TotalRequests = aggregate.TotalRequests,
            AverageResponseMs = Math.Round(aggregate.AverageResponseMs, 2),
            ErrorPercentage = Math.Round(aggregate.ErrorPercentage, 2),
            AnomalyCount = anomalyCount,
            FromUtc = DateTime.SpecifyKind(fromUtc, DateTimeKind.Utc),
            ToUtc = DateTime.SpecifyKind(toUtc, DateTimeKind.Utc)
        };
    }

    public async Task<IReadOnlyList<MetricHistoryPointDto>> GetHistoryAsync(
        MetricQuery query,
        CancellationToken cancellationToken = default)
    {
        var (fromUtc, toUtc) = ResolveRange(query);
        await EnsureEndpointExistsAsync(query.EndpointId, cancellationToken);

        var rows = await _buckets.ListHistoryAsync(query.EndpointId, fromUtc, toUtc, cancellationToken);
        return rows.Select(row => new MetricHistoryPointDto
        {
            BucketTime = DateTime.SpecifyKind(row.BucketTime, DateTimeKind.Utc),
            RequestCount = row.RequestCount,
            ErrorCount = row.ErrorCount,
            AvgResponseMs = Math.Round(row.AvgResponseMs, 2),
            ErrorRate = Math.Round(row.ErrorRate, 2)
        }).ToList();
    }

    private async Task EnsureEndpointExistsAsync(Guid? endpointId, CancellationToken cancellationToken)
    {
        if (endpointId is null)
        {
            return;
        }

        _ = await _endpoints.GetByIdAsync(endpointId.Value, cancellationToken)
            ?? throw new NotFoundException("The endpoint was not found.");
    }

    private static (DateTime FromUtc, DateTime ToUtc) ResolveRange(MetricQuery query)
    {
        var toUtc = query.ToUtc?.ToUniversalTime() ?? DateTime.UtcNow.AddMinutes(1);
        var fromUtc = query.FromUtc?.ToUniversalTime() ?? toUtc.AddMinutes(-DefaultLookbackMinutes);

        if (fromUtc >= toUtc)
        {
            throw new ValidationException(["The start of the range must be earlier than the end."]);
        }

        if (toUtc - fromUtc > TimeSpan.FromDays(MaxRangeDays))
        {
            throw new ValidationException([$"The requested range cannot exceed {MaxRangeDays} days."]);
        }

        return (fromUtc, toUtc);
    }
}

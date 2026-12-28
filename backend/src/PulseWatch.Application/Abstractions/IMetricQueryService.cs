using PulseWatch.Application.Contracts.Metrics;

namespace PulseWatch.Application.Abstractions;

public interface IMetricQueryService
{
    Task<MetricSummaryDto> GetSummaryAsync(MetricQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MetricHistoryPointDto>> GetHistoryAsync(MetricQuery query, CancellationToken cancellationToken = default);
}

using PulseWatch.Domain.Entities;

namespace PulseWatch.Application.Abstractions.Persistence;

public interface IAnomalyEventRepository
{
    Task<bool> ExistsAsync(
        Guid endpointId,
        DateTime observationTime,
        string metricName,
        string detectionSource,
        CancellationToken cancellationToken = default);

    Task InsertAsync(AnomalyEvent anomalyEvent, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AnomalyEvent>> ListRecentAsync(
        Guid? endpointId,
        int take,
        CancellationToken cancellationToken = default);
}

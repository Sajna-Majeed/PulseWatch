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

    Task<IReadOnlyList<AnomalyEvent>> ListAsync(
        Guid? endpointId,
        string? metricName,
        string? severity,
        DateTime? fromUtc,
        DateTime? toUtc,
        int take,
        CancellationToken cancellationToken = default) =>
        ListRecentAsync(endpointId, take, cancellationToken);

    Task<int> CountAsync(
        Guid? endpointId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}

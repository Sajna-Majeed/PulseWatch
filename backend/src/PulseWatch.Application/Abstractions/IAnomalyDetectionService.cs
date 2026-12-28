using PulseWatch.Application.Contracts.Anomalies;

namespace PulseWatch.Application.Abstractions;

public interface IAnomalyDetectionService
{
    Task<AnomalyDetectionRunDto> DetectResponseTimeAsync(Guid endpointId, CancellationToken cancellationToken = default);
    Task<AnomalyDetectionRunDto> RetrainQueuedAsync(Guid modelRunId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AnomalyEventDto>> ListRecentAsync(Guid? endpointId, int take, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AnomalyEventDto>> ListAsync(AnomalyListQuery query, CancellationToken cancellationToken = default);
}

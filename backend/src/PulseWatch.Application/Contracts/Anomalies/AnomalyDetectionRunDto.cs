namespace PulseWatch.Application.Contracts.Anomalies;

public sealed class AnomalyDetectionRunDto
{
    public required Guid ModelRunId { get; init; }
    public required Guid EndpointId { get; init; }
    public required string ModelType { get; init; }
    public required int ModelVersion { get; init; }
    public required string Status { get; init; }
    public required int TrainingRecordCount { get; init; }
    public required int ObservationCount { get; init; }
    public required int AnomalyCount { get; init; }
    public required DateTime TrainingStartedAt { get; init; }
    public DateTime? TrainingCompletedAt { get; init; }
}

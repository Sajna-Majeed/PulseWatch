namespace PulseWatch.Application.Contracts.Anomalies;

public sealed class AnomalyEventDto
{
    public required Guid Id { get; init; }
    public required Guid EndpointId { get; init; }
    public required DateTime DetectedAt { get; init; }
    public required DateTime ObservationTime { get; init; }
    public required string MetricName { get; init; }
    public required double ObservedValue { get; init; }
    public required double AnomalyScore { get; init; }
    public string? Severity { get; init; }
    public int? ModelVersion { get; init; }
    public required string Status { get; init; }
}

namespace PulseWatch.Domain.Entities;

public sealed class AnomalyEvent
{
    public Guid Id { get; set; }
    public Guid EndpointId { get; set; }
    public DateTime DetectedAtUtc { get; set; }
    public DateTime ObservationTimestampUtc { get; set; }
    public string MetricName { get; set; } = string.Empty;
    public double ObservedValue { get; set; }
    public double AnomalyScore { get; set; }
    public string DetectionSource { get; set; } = string.Empty;
    public Guid? ModelRunId { get; set; }
    public string? Severity { get; set; }
    public string? Description { get; set; }
}

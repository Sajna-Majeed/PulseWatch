namespace PulseWatch.Domain.Entities;

public sealed class AnomalyEvent
{
    public Guid Id { get; set; }
    public Guid EndpointId { get; set; }
    public Guid? ModelRunId { get; set; }
    public DateTime DetectedAt { get; set; }
    public DateTime ObservationTime { get; set; }
    public string MetricName { get; set; } = string.Empty;
    public double ObservedValue { get; set; }
    public double AnomalyScore { get; set; }
    public string? Severity { get; set; }
    public string? Description { get; set; }
    public string Status { get; set; } = "Open";
    public string DetectionSource { get; set; } = "MlModel";
    public int? ModelVersion { get; set; }
}

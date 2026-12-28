namespace PulseWatch.Domain.Entities;

public sealed class ModelRun
{
    public Guid Id { get; set; }
    public string ModelType { get; set; } = string.Empty;
    public int Version { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime TrainingStartedAtUtc { get; set; }
    public DateTime? TrainingCompletedAtUtc { get; set; }
    public DateTime? DatasetStartUtc { get; set; }
    public DateTime? DatasetEndUtc { get; set; }
    public int? ObservationCount { get; set; }
    public Guid? EndpointId { get; set; }
    public string? EvaluationMetricsJson { get; set; }
    public bool IsActive { get; set; }
    public string? ArtifactFileName { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

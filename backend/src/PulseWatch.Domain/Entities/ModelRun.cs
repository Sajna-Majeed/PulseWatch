namespace PulseWatch.Domain.Entities;

public sealed class ModelRun
{
    public Guid Id { get; set; }
    public string ModelType { get; set; } = string.Empty;
    public int ModelVersion { get; set; }
    public string? ModelPath { get; set; }
    public DateTime TrainingStartedAt { get; set; }
    public DateTime? TrainingCompletedAt { get; set; }
    public int? TrainingRecordCount { get; set; }
    public string? EvaluationMetrics { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public Guid? EndpointId { get; set; }
    public DateTime CreatedAt { get; set; }
}

namespace PulseWatch.Application.Contracts.Models;

public sealed class ModelRunDto
{
    public required Guid Id { get; init; }
    public Guid? EndpointId { get; init; }
    public required string ModelType { get; init; }
    public required int ModelVersion { get; init; }
    public required string Status { get; init; }
    public required bool IsActive { get; init; }
    public required DateTime TrainingStartedAt { get; init; }
    public DateTime? TrainingCompletedAt { get; init; }
    public int? TrainingRecordCount { get; init; }
    public string? FailureReason { get; init; }
}

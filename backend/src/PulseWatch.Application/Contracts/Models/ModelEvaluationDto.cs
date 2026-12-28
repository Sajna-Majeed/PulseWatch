namespace PulseWatch.Application.Contracts.Models;

public sealed class ModelEvaluationDto
{
    public required Guid ModelRunId { get; init; }
    public Guid? EndpointId { get; init; }
    public required string ModelType { get; init; }
    public required int ModelVersion { get; init; }
    public required string Status { get; init; }
    public string? EvaluationJson { get; init; }
}

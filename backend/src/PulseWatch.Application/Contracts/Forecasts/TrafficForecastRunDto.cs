namespace PulseWatch.Application.Contracts.Forecasts;

public sealed class TrafficForecastRunDto
{
    public required Guid ModelRunId { get; init; }
    public required Guid EndpointId { get; init; }
    public required string ModelType { get; init; }
    public required int ModelVersion { get; init; }
    public required string Status { get; init; }
    public required int TrainingRecordCount { get; init; }
    public required int Horizon { get; init; }
    public required DateTime TrainingStartedAt { get; init; }
    public DateTime? TrainingCompletedAt { get; init; }
    public required IReadOnlyList<ForecastPointDto> Forecasts { get; init; }
    public ForecastEvaluationDto? Evaluation { get; init; }
}

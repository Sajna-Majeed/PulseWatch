namespace PulseWatch.Application.Contracts.Forecasts;

public sealed class ForecastEvaluationDto
{
    public required Guid ModelRunId { get; init; }
    public required Guid EndpointId { get; init; }
    public required int ModelVersion { get; init; }
    public required int TrainCount { get; init; }
    public required int TestCount { get; init; }
    public required double MeanAbsoluteError { get; init; }
    public required double RootMeanSquaredError { get; init; }
    public double? MeanAbsolutePercentageError { get; init; }
    public required double BaselineMeanAbsoluteError { get; init; }
    public required double BaselineRootMeanSquaredError { get; init; }
    public double? BaselineMeanAbsolutePercentageError { get; init; }
    public required string BaselineName { get; init; }
}

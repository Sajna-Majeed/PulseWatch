namespace PulseWatch.Application.Contracts.Forecasts;

public sealed class TrafficForecastModelOutput
{
    public required IReadOnlyList<TrafficForecastPrediction> Predictions { get; init; }
    public required byte[] ModelArtifact { get; init; }
    public required int TrainingRecordCount { get; init; }
}

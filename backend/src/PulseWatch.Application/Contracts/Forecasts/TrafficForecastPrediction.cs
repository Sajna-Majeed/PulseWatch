namespace PulseWatch.Application.Contracts.Forecasts;

public sealed class TrafficForecastPrediction
{
    public required int Step { get; init; }
    public required float PredictedRequestCount { get; init; }
    public float? LowerBound { get; init; }
    public float? UpperBound { get; init; }
}

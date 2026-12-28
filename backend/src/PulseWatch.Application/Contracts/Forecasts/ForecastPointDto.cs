namespace PulseWatch.Application.Contracts.Forecasts;

public sealed class ForecastPointDto
{
    public required DateTime ForecastTime { get; init; }
    public required double PredictedRequestCount { get; init; }
    public double? LowerBound { get; init; }
    public double? UpperBound { get; init; }
    public int? ActualRequestCount { get; init; }
}

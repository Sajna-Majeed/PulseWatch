namespace PulseWatch.Application.Contracts.Forecasts;

public sealed class TrafficPoint
{
    public required DateTime TimestampUtc { get; init; }
    public required float RequestCount { get; init; }
}

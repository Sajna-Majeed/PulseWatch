namespace PulseWatch.Application.Contracts.Metrics;

public sealed class MetricHistoryPointDto
{
    public required DateTime BucketTime { get; init; }
    public required int RequestCount { get; init; }
    public required int ErrorCount { get; init; }
    public required double AvgResponseMs { get; init; }
    public required double ErrorRate { get; init; }
}

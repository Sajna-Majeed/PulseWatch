namespace PulseWatch.Application.Contracts.Metrics;

public sealed class MetricSummaryDto
{
    public required int TotalEndpoints { get; init; }
    public required int ActiveEndpoints { get; init; }
    public required long TotalRequests { get; init; }
    public required double AverageResponseMs { get; init; }
    public required double ErrorPercentage { get; init; }
    public required int AnomalyCount { get; init; }
    public required DateTime FromUtc { get; init; }
    public required DateTime ToUtc { get; init; }
}

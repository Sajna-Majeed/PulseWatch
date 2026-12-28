namespace PulseWatch.Domain.Entities;

public sealed class ForecastResult
{
    public long Id { get; set; }
    public Guid ModelRunId { get; set; }
    public Guid EndpointId { get; set; }
    public DateTime ForecastGeneratedAtUtc { get; set; }
    public DateTime TargetTimestampUtc { get; set; }
    public double PredictedRequestCount { get; set; }
    public double? LowerBound { get; set; }
    public double? UpperBound { get; set; }
    public int? ActualRequestCount { get; set; }
    public DateTime? EvaluatedAtUtc { get; set; }
}

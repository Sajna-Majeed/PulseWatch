namespace PulseWatch.Domain.Entities;

public sealed class MetricHistoryPoint
{
    public DateTime BucketTime { get; set; }
    public int RequestCount { get; set; }
    public int ErrorCount { get; set; }
    public double AvgResponseMs { get; set; }
    public double ErrorRate { get; set; }
}
